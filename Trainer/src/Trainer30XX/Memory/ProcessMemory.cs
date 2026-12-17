using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Trainer30XX.Memory;

/// <summary>Erro de leitura/escrita na memória do processo alvo.</summary>
public sealed class MemoryAccessException(string message, nint address, Exception? inner = null)
    : Exception(message, inner)
{
    public nint Address { get; } = address;
}

/// <summary>Região de memória privada e gravável do jogo (heap), usada na busca de objetos.</summary>
public readonly record struct MemoryRegion(nint Address, long Size);

/// <summary>Acesso tipado à memória de um processo externo (leitura e escrita).</summary>
public sealed class ProcessMemory : IDisposable
{
    private const uint ProcessSuspendResume = 0x0800;
    private const uint ProcessVmOperation = 0x0008;
    private const uint ProcessVmRead = 0x0010;
    private const uint ProcessVmWrite = 0x0020;
    private const uint ProcessQueryInformation = 0x0400;

    private const long MinValidPointer = 0x10000;
    private const long MaxValidPointer = 0x7FFFFFFFFFFF;

    private SafeProcessHandle? _handle;

    public int ProcessId { get; private set; }
    public bool IsAttached => _handle is { IsInvalid: false, IsClosed: false };

    public void Attach(Process process)
    {
        Detach();
        var handle = NativeMethods.OpenProcess(
            ProcessVmOperation | ProcessVmRead | ProcessVmWrite | ProcessQueryInformation | ProcessSuspendResume,
            false, process.Id);
        if (handle.IsInvalid)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Não foi possível abrir o processo do jogo.");
        _handle = handle;
        ProcessId = process.Id;
    }

    public void Detach()
    {
        _handle?.Dispose();
        _handle = null;
        ProcessId = 0;
    }

    public static bool IsPlausiblePointer(nint value) => (long)value is >= MinValidPointer and <= MaxValidPointer;

    public byte[] ReadBytes(nint address, int length)
    {
        var buffer = new byte[length];
        if (!TryReadInto(address, buffer))
            throw new MemoryAccessException($"Falha ao ler {length} bytes em 0x{address:X}.", address);
        return buffer;
    }

    /// <summary>Lê para um buffer existente; devolve false se a leitura não foi completa.</summary>
    public bool TryReadInto(nint address, Span<byte> buffer)
    {
        EnsureAttached();
        return NativeMethods.ReadProcessMemory(_handle!, address, ref MemoryMarshal.GetReference(buffer),
            buffer.Length, out var read) && read == buffer.Length;
    }

    public T Read<T>(nint address) where T : unmanaged
    {
        Span<byte> buffer = stackalloc byte[Unsafe.SizeOf<T>()];
        if (!TryReadInto(address, buffer))
            throw new MemoryAccessException($"Falha ao ler {typeof(T).Name} em 0x{address:X}.", address);
        return MemoryMarshal.Read<T>(buffer);
    }

    public bool TryRead<T>(nint address, out T value) where T : unmanaged
    {
        Span<byte> buffer = stackalloc byte[Unsafe.SizeOf<T>()];
        if (IsPlausiblePointer(address) && TryReadInto(address, buffer))
        {
            value = MemoryMarshal.Read<T>(buffer);
            return true;
        }
        value = default;
        return false;
    }

    /// <summary>Lê um ponteiro; devolve 0 se for inválido ou ilegível.</summary>
    public nint ReadPointer(nint address)
    {
        if (!TryRead<nint>(address, out var value)) return 0;
        return IsPlausiblePointer(value) ? value : 0;
    }

    public void Write<T>(nint address, T value) where T : unmanaged
    {
        EnsureAttached();
        Span<byte> buffer = stackalloc byte[Unsafe.SizeOf<T>()];
        MemoryMarshal.Write(buffer, in value);
        if (!NativeMethods.WriteProcessMemory(_handle!, address, ref MemoryMarshal.GetReference(buffer),
                buffer.Length, out var written) || written != buffer.Length)
            throw new MemoryAccessException($"Falha ao escrever {typeof(T).Name} em 0x{address:X}.", address);
    }

    public void WriteBytes(nint address, ReadOnlySpan<byte> data)
    {
        EnsureAttached();
        var buffer = data.ToArray();
        if (!NativeMethods.WriteProcessMemory(_handle!, address, ref MemoryMarshal.GetArrayDataReference(buffer),
                buffer.Length, out var written) || written != buffer.Length)
            throw new MemoryAccessException($"Falha ao escrever {buffer.Length} bytes em 0x{address:X}.", address);
    }

    /// <summary>Aloca uma região executável o mais perto possível de <paramref name="near"/> (alcance de jmp rel32).</summary>
    public nint AllocateExecutableNear(nint near, int size)
    {
        EnsureAttached();
        const uint commitReserve = 0x3000; // MEM_COMMIT | MEM_RESERVE
        const long step = 0x10000;
        const long maxDistance = 0x70000000;

        var start = (long)near & ~(step - 1);
        for (long delta = step; delta < maxDistance; delta += step)
        {
            foreach (var candidate in new[] { start - delta, start + delta })
            {
                if (candidate <= 0x10000) continue;
                var result = NativeMethods.VirtualAllocEx(_handle!, (nint)candidate, size, commitReserve,
                    NativeMethods.PageExecuteReadWrite);
                if (result != 0) return result;
            }
        }
        throw new MemoryAccessException("Não foi possível alocar memória perto do código do jogo.", near);
    }

    /// <summary>Escreve bytes em páginas protegidas (código), restaurando a proteção original.</summary>
    public void WriteProtected(nint address, ReadOnlySpan<byte> data)
    {
        EnsureAttached();
        var buffer = data.ToArray();
        if (!NativeMethods.VirtualProtectEx(_handle!, address, buffer.Length, NativeMethods.PageExecuteReadWrite, out var old))
            throw new MemoryAccessException("VirtualProtectEx falhou.", address);
        try
        {
            if (!NativeMethods.WriteProcessMemory(_handle!, address, ref MemoryMarshal.GetArrayDataReference(buffer),
                    buffer.Length, out var written) || written != buffer.Length)
                throw new MemoryAccessException($"Falha ao escrever {buffer.Length} bytes em 0x{address:X}.", address);
        }
        finally
        {
            NativeMethods.VirtualProtectEx(_handle!, address, buffer.Length, old, out _);
            NativeMethods.FlushInstructionCache(_handle!, address, buffer.Length);
        }
    }

    /// <summary>Congela todas as threads do jogo (para alterar código com segurança).</summary>
    public void SuspendProcess()
    {
        EnsureAttached();
        NativeMethods.NtSuspendProcess(_handle!);
    }

    public void ResumeProcess()
    {
        EnsureAttached();
        NativeMethods.NtResumeProcess(_handle!);
    }

    /// <summary>Regiões privadas, confirmadas e graváveis (onde o jogo aloca seus objetos).</summary>
    public List<MemoryRegion> EnumerateHeapRegions()
    {
        EnsureAttached();
        var result = new List<MemoryRegion>();
        nint address = 0;
        var size = Marshal.SizeOf<NativeMethods.MemoryBasicInformation>();
        while (NativeMethods.VirtualQueryEx(_handle!, address, out var info, size) != 0)
        {
            if (info.State == NativeMethods.MemCommit && info.Type == NativeMethods.MemPrivate &&
                info.Protect is NativeMethods.PageReadWrite or NativeMethods.PageExecuteReadWrite)
                result.Add(new MemoryRegion(info.BaseAddress, info.RegionSize));

            var next = (long)info.BaseAddress + (long)info.RegionSize;
            if (next <= (long)address || next >= MaxValidPointer) break;
            address = (nint)next;
        }
        return result;
    }

    private void EnsureAttached()
    {
        if (!IsAttached) throw new InvalidOperationException("Nenhum processo anexado.");
    }

    public void Dispose() => Detach();
}
