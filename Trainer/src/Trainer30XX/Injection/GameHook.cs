using Trainer30XX.Memory;

namespace Trainer30XX.Injection;

/// <summary>
/// Executa funções do próprio jogo na thread principal dele.
/// <para>
/// Instala um desvio no início da função de atualização da partida (chamada todo quadro). O desvio verifica uma
/// "caixa de correio"; quando há um pedido, chama a função pedida (até 4 argumentos) e guarda o retorno.
/// Assim a chamada acontece entre quadros, no contexto normal do jogo, sem criar threads.
/// </para>
/// </summary>
public sealed class GameHook(ProcessMemory memory) : IDisposable
{
    /// <summary>RVA da função que monta o HUD da partida (roda a cada quadro em jogo), 30XX 1.4.1.</summary>
    public const int FrameUpdateRva = 0x50D8A0;

    /// <summary>Bytes originais esperados (mov rax, rsp; mov [rax+8], rbx) — conferidos antes de alterar qualquer coisa.</summary>
    private static readonly byte[] StolenBytes = [0x48, 0x8B, 0xC4, 0x48, 0x89, 0x58, 0x08];

    private const int MailboxOffset = 0x200;
    private const int CaveSize = 0x1000;

    // Estados do pedido
    private const int Idle = 0, Pending = 1, Running = 2, Done = 3;

    private readonly object _callLock = new();
    private nint _hookAddress;
    private nint _cave;
    private nint _mailbox;

    public bool IsInstalled { get; private set; }

    public void Install(nint moduleBase)
    {
        if (IsInstalled) return;
        _hookAddress = moduleBase + FrameUpdateRva;

        var original = memory.ReadBytes(_hookAddress, StolenBytes.Length);
        if (!original.AsSpan().SequenceEqual(StolenBytes))
            throw new InvalidOperationException(
                $"O código da atualização do jogo não é o esperado ({Convert.ToHexString(original)}). " +
                "O jogo provavelmente foi atualizado; refaça o mapeamento.");

        _cave = memory.AllocateExecutableNear(_hookAddress, CaveSize);
        _mailbox = _cave + MailboxOffset;
        memory.WriteBytes(_cave, BuildCave());

        var jump = new byte[StolenBytes.Length];
        jump[0] = 0xE9;
        BitConverter.GetBytes(checked((int)(_cave - (_hookAddress + 5)))).CopyTo(jump, 1);
        for (var i = 5; i < jump.Length; i++) jump[i] = 0x90; // nop no que sobra

        PatchSuspended(jump);
        IsInstalled = true;
    }

    public void Uninstall()
    {
        if (!IsInstalled) return;
        IsInstalled = false;
        try { PatchSuspended(StolenBytes); }
        catch (Exception ex) when (ex is MemoryAccessException or InvalidOperationException) { /* jogo já fechou */ }
    }

    /// <summary>Máximo de argumentos inteiros/ponteiros por chamada (4 em registradores + 8 na pilha).</summary>
    public const int MaxArgs = 12;

    private const int TimeoutMs = 3000;

    /// <summary>Área de rascunho zerada a cada chamada, para argumentos que são ponteiros para estruturas.</summary>
    public nint Scratch => _mailbox + ScratchOffset;
    public const int ScratchSize = 0x200;
    private const int ScratchOffset = 0x100;
    private const int ArgsOffset = 0x10;
    private const int ReturnOffset = ArgsOffset + MaxArgs * 8;
    private const int RepeatOffset = ReturnOffset + 8;
    /// <summary>Bytes do rascunho zerados antes de cada repetição (a função pode escrever neles).</summary>
    private const int ScratchZeroed = 0x80;

    /// <summary>Chama uma função nativa do jogo na thread principal e devolve o valor de RAX.</summary>
    public nint Call(nint function, params nint[] args) => CallRepeated(function, 1, args);

    /// <summary>
    /// Chama a função <paramref name="repeat"/> vezes seguidas no mesmo quadro, com os mesmos argumentos
    /// (o rascunho é zerado antes de cada vez). Devolve o RAX da última.
    /// </summary>
    public nint CallRepeated(nint function, int repeat, params nint[] args)
    {
        repeat = Math.Clamp(repeat, 1, 10_000);
        if (!IsInstalled) throw new InvalidOperationException("Gancho não instalado.");
        if (args.Length > MaxArgs) throw new ArgumentException($"No máximo {MaxArgs} argumentos.", nameof(args));

        lock (_callLock)
        {
            memory.WriteBytes(Scratch, new byte[ScratchSize]);
            memory.Write(_mailbox + 0x08, function);
            for (var i = 0; i < MaxArgs; i++)
                memory.Write(_mailbox + ArgsOffset + i * 8, i < args.Length ? args[i] : 0);
            memory.Write(_mailbox + RepeatOffset, repeat);
            memory.Write(_mailbox, Pending); // por último: libera o pedido

            var deadline = Environment.TickCount64 + TimeoutMs;
            while (Environment.TickCount64 < deadline)
            {
                if (memory.Read<int>(_mailbox) == Done)
                {
                    var result = memory.Read<nint>(_mailbox + ReturnOffset);
                    memory.Write(_mailbox, Idle);
                    return result;
                }
                Thread.Sleep(2);
            }

            // Ainda pendente (menu, carregamento, pausa total): cancela. Se já estava rodando, aguarda terminar.
            if (memory.Read<int>(_mailbox) == Pending)
            {
                memory.Write(_mailbox, Idle);
                throw new TimeoutException("O jogo não executou o pedido (você está numa fase, fora de menus?).");
            }

            for (var i = 0; i < 1000 && memory.Read<int>(_mailbox) == Running; i++) Thread.Sleep(10);
            memory.Write(_mailbox, Idle);
            throw new TimeoutException("A chamada no jogo demorou demais.");
        }
    }

    private void PatchSuspended(ReadOnlySpan<byte> bytes)
    {
        memory.SuspendProcess();
        try { memory.WriteProtected(_hookAddress, bytes); }
        finally { memory.ResumeProcess(); }
    }

    /// <summary>Monta o código do desvio (x64). Preserva os argumentos da função original (rcx, rdx, r8, r9, xmm0–3).
    /// Layout da caixa de correio: +0 estado, +8 função, +10h argumentos (12 × 8), +70h retorno, +78h repetições, +100h rascunho.</summary>
    private byte[] BuildCave()
    {
        var code = new List<byte>();
        var cave = _cave;
        var box = _mailbox;

        // instrução com operando [rip+disp32]; <trailing> = bytes de imediato após o disp32
        void RipRelative(ReadOnlySpan<byte> opcode, nint target, int trailing = 0)
        {
            code.AddRange(opcode.ToArray());
            var next = cave + code.Count + 4 + trailing;
            code.AddRange(BitConverter.GetBytes(checked((int)(target - next))));
        }

        // cmp dword [cmd], Pending ; jne -> instruções originais
        RipRelative([0x83, 0x3D], box, 1);
        code.Add(Pending);
        code.AddRange([0x0F, 0x85, 0, 0, 0, 0]);
        var jneFix = code.Count - 4;

        code.AddRange([0x51, 0x52, 0x41, 0x50, 0x41, 0x51]);  // push rcx, rdx, r8, r9
        code.Add(0x57);                                       // push rdi (usado para zerar o rascunho)
        // Pilha: [0..20h) sombra, [20h..60h) argumentos 5–12, [60h..A0h) xmm0–3. 5 pushes + A0h mantêm o alinhamento.
        code.AddRange([0x48, 0x81, 0xEC, 0xA0, 0, 0, 0]);    // sub rsp, 0A0h
        code.AddRange([0xF3, 0x0F, 0x7F, 0x44, 0x24, 0x60]);  // movdqu [rsp+60h], xmm0
        code.AddRange([0xF3, 0x0F, 0x7F, 0x4C, 0x24, 0x70]);  // movdqu [rsp+70h], xmm1
        code.AddRange([0xF3, 0x0F, 0x7F, 0x94, 0x24, 0x80, 0, 0, 0]); // movdqu [rsp+80h], xmm2
        code.AddRange([0xF3, 0x0F, 0x7F, 0x9C, 0x24, 0x90, 0, 0, 0]); // movdqu [rsp+90h], xmm3

        RipRelative([0xC7, 0x05], box, 4);                     // mov dword [cmd], Running
        code.AddRange(BitConverter.GetBytes(Running));

        var loopStart = code.Count;
        RipRelative([0x48, 0x8D, 0x3D], box + ScratchOffset);  // lea rdi, [rascunho]
        code.AddRange([0x31, 0xC0]);                           // xor eax, eax
        code.AddRange([0xB9, ScratchZeroed, 0, 0, 0]);         // mov ecx, 80h
        code.AddRange([0xF3, 0xAA]);                           // rep stosb

        for (var i = 4; i < MaxArgs; i++)
        {
            RipRelative([0x48, 0x8B, 0x05], box + ArgsOffset + i * 8); // mov rax, [arg i]
            code.AddRange([0x48, 0x89, 0x44, 0x24, (byte)(0x20 + (i - 4) * 8)]); // mov [rsp+20h+..], rax
        }
        RipRelative([0x48, 0x8B, 0x0D], box + ArgsOffset);         // mov rcx, [a0]
        RipRelative([0x48, 0x8B, 0x15], box + ArgsOffset + 0x08);  // mov rdx, [a1]
        RipRelative([0x4C, 0x8B, 0x05], box + ArgsOffset + 0x10);  // mov r8,  [a2]
        RipRelative([0x4C, 0x8B, 0x0D], box + ArgsOffset + 0x18);  // mov r9,  [a3]
        RipRelative([0x48, 0x8B, 0x05], box + 0x08);               // mov rax, [fn]
        code.AddRange([0xFF, 0xD0]);                               // call rax
        RipRelative([0x48, 0x89, 0x05], box + ReturnOffset);       // mov [ret], rax
        RipRelative([0xFF, 0x0D], box + RepeatOffset);             // dec dword [repetições]
        code.AddRange([0x0F, 0x85]);                               // jnz início do laço
        code.AddRange(BitConverter.GetBytes(loopStart - (code.Count + 4)));

        RipRelative([0xC7, 0x05], box, 4);                     // mov dword [cmd], Done
        code.AddRange(BitConverter.GetBytes(Done));

        code.AddRange([0xF3, 0x0F, 0x6F, 0x44, 0x24, 0x60]);  // movdqu xmm0, [rsp+60h]
        code.AddRange([0xF3, 0x0F, 0x6F, 0x4C, 0x24, 0x70]);  // movdqu xmm1, [rsp+70h]
        code.AddRange([0xF3, 0x0F, 0x6F, 0x94, 0x24, 0x80, 0, 0, 0]); // movdqu xmm2, [rsp+80h]
        code.AddRange([0xF3, 0x0F, 0x6F, 0x9C, 0x24, 0x90, 0, 0, 0]); // movdqu xmm3, [rsp+90h]
        code.AddRange([0x48, 0x81, 0xC4, 0xA0, 0, 0, 0]);    // add rsp, 0A0h
        code.Add(0x5F);                                       // pop rdi
        code.AddRange([0x41, 0x59, 0x41, 0x58, 0x5A, 0x59]);  // pop r9, r8, rdx, rcx

        var rel = BitConverter.GetBytes(code.Count - (jneFix + 4));
        for (var i = 0; i < 4; i++) code[jneFix + i] = rel[i];

        code.AddRange(StolenBytes);                            // instrução original deslocada
        code.AddRange([0xFF, 0x25, 0, 0, 0, 0]);               // jmp [rip+0]
        code.AddRange(BitConverter.GetBytes((long)(_hookAddress + StolenBytes.Length)));

        if (code.Count >= MailboxOffset) throw new InvalidOperationException("Código do desvio grande demais.");
        return code.ToArray();
    }

    /// <summary>Gera o código do desvio para endereços fictícios (diagnóstico: conferir a montagem).</summary>
    internal static byte[] BuildForInspection(nint cave, nint hookAddress)
    {
        var hook = new GameHook(new ProcessMemory()) { _cave = cave, _mailbox = cave + MailboxOffset, _hookAddress = hookAddress };
        return hook.BuildCave();
    }

    public void Dispose() => Uninstall();
}
