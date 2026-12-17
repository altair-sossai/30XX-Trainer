namespace Trainer30XX.Game;

/// <summary>
/// Offsets do 30XX 1.4.1 (Steam), todos relativos ao módulo <c>30XX.exe</c> ou ao objeto indicado.
/// Origem e validação de cada um: MAPEAMENTO.md (seções 4 e 4.1).
/// </summary>
public static class GameOffsets
{
    public const string ProcessName = "30XX";
    public const string Module = "30XX.exe";

    /// <summary>Endereços estáticos (RVA a partir da base do 30XX.exe).</summary>
    public static class Static
    {
        /// <summary>Ponteiro para o <c>sPlayer</c> do jogador 1.</summary>
        public const int PlayerPointer = 0xA79BE0;

        /// <summary>Memoria (moeda permanente), int.</summary>
        public const int Memoria = 0xA7A268;
        public const int MemoriaCap = 999_999;

        /// <summary>Nuts da partida = ganhos − gastos (o HUD calcula a diferença; nenhum dos dois é o valor exibido).</summary>
        public const int NutsGained = 0x4B6A2E8;
        public const int NutsSpent = 0x4B6A2DC;

        /// <summary>Trocas de item ("rerolls") disponíveis, int. O jogo só deixa trocar um aug se for &gt; 0.</summary>
        public const int Rerolls = 0xA7C530;

        /// <summary><c>std::vector&lt;int&gt;</c> com as opções de "Select an Aug!" (baú, gatinho, prêmios).</summary>
        public const int AugOffer = 0x4B679A0;

        /// <summary>Bloco do desafio "BONUS" lido pelo HUD.</summary>
        public const int ChallengeType = 0x4DACFD0;   // double
        public const int ChallengeGoal = 0x4DACFD8;   // double
        public const int ChallengeActive = 0x4DACFE4; // byte
        public const int ChallengeAchieved = 0x4DACFE5; // byte
        public const int ChallengeTime = 0x4DAD038;   // double
    }

    /// <summary>Unidade (jogador e bosses compartilham o layout).</summary>
    public static class Unit
    {
        public const int Name = 0xA0;    // char[16]
        public const int MaxHp = 0x1B8;  // int × 100
        public const int Hp = 0x1C0;     // int × 100
        public const int HpScale = 100;
    }

    public static class Player
    {
        /// <summary>Cópias extras do próximo aug acumulável (Triplicate Spirits põe 2).</summary>
        public const int ExtraCopies = 0x83C;
        /// <summary>Augs: <c>std::vector&lt;int&gt;</c> com um ID por unidade (pilhas são IDs repetidos).</summary>
        public const int Augs = 0x20E0;
        /// <summary>Cópia da lista de augs mantida pelo jogo em paralelo (mesmo conteúdo).</summary>
        public const int AugsMirror = 0x20F8;
        /// <summary>Cores: <c>std::vector</c> de structs de 104 bytes, ID no início.</summary>
        public const int Cores = 0x2110;
        public const int CoreStride = 104;

        /// <summary>Atributos do menu de pausa (int64, bônus somado à base). Validados escrevendo e lendo a tela.</summary>
        public const int Strength = 0x628; // punho
        public const int Power = 0x658;    // raio
        public const int Speed = 0x610;    // seta de avanço
        public const int Jump = 0x620;     // seta para cima
    }

    /// <summary>Item solto no mapa.</summary>
    public static class Pickup
    {
        public const int Kind = 0x154;
        public const int AugKind = 536;
        public const int ItemId = 0x1B0;
    }

    /// <summary><c>std::vector</c> do MSVC: {first, last, end}.</summary>
    public static class Vector
    {
        public const int First = 0x0;
        public const int Last = 0x8;
        public const int End = 0x10;
    }

    /// <summary>RVAs das vtables (RTTI) usadas para achar objetos vivos no heap.</summary>
    public static class VTable
    {
        public const int Pickup = 0x8B3EF0;

        public static readonly IReadOnlyDictionary<int, string> Bosses = new Dictionary<int, string>
        {
            [0x8696E0] = "BossChurch",
            [0x86A0C0] = "BossClock",
            [0x86A5E0] = "BossCyber",
            [0x86ACD0] = "BossDustria",
            [0x86B770] = "BossEcho",
            [0x86BAB0] = "BossEllie",
            [0x86C4B8] = "BossHoot",
            [0x86C7F8] = "BossHootLegend",
            [0x86CB60] = "BossWater",
            [0x86E028] = "BossWirehead",
            [0x86E3B8] = "BossZen",
        };
    }
}
