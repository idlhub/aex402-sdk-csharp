using Solnet.Wallet;

namespace AeX402;

/// <summary>
/// Constants for the AeX402 AMM Program
/// </summary>
public static class Constants
{
    // ============================================================================
    // Program ID
    // ============================================================================

    /// <summary>
    /// AeX402 Program ID on Solana Devnet/Mainnet
    /// </summary>
    public const string ProgramIdString = "3AMM53MsJZy2Jvf7PeHHga3bsGjWV4TSaYz29WUtcdje";
    public static readonly PublicKey ProgramId = new(ProgramIdString);

    // ============================================================================
    // Token Programs
    // ============================================================================

    public const string TokenProgramIdString = "TokenkegQfeZyiNwAJbNbGKPFXCWuBvf9Ss623VQ5DA";
    public static readonly PublicKey TokenProgramId = new(TokenProgramIdString);

    public const string Token2022ProgramIdString = "TokenzQdBNbLqP5VEhdkAS6EPFLC1PHnBqCXEpPxuEb";
    public static readonly PublicKey Token2022ProgramId = new(Token2022ProgramIdString);

    // ============================================================================
    // Pool Constants
    // ============================================================================

    public const ulong MinAmp = 1;
    public const ulong MaxAmp = 100000;
    public const ulong DefaultFeeBps = 30;
    public const ulong AdminFeePct = 50;
    public const ulong MinSwap = 100000;
    public const ulong MinDeposit = 100000000;
    public const int NewtonIterations = 255;
    public const int RampMinDuration = 86400; // 1 day in seconds
    public const int CommitDelay = 3600;      // 1 hour in seconds
    public const ulong MigrationFeeBps = 1337;
    public const int MaxTokens = 8;

    // Account sizes
    public const int PoolSize = 1024;
    public const int NPoolSize = 2048;

    // ============================================================================
    // Analytics Constants
    // ============================================================================

    public const int BloomSize = 128;
    public const int Ohlcv24h = 24;
    public const int Ohlcv7d = 7;
    public const int SlotsPerHour = 9000;  // ~400ms * 9000 = 1 hour
    public const int SlotsPerDay = 216000; // 24 hours

    // ============================================================================
    // Circuit Breaker Constants
    // ============================================================================

    public const int CbPriceDevBps = 1000;      // 10% price deviation triggers
    public const int CbVolumeMult = 10;          // Volume > 10x avg triggers
    public const int CbCooldownSlots = 9000;     // ~1 hour cooldown
    public const int CbAutoResumeSlots = 54000;  // 6 hour auto-resume

    // ============================================================================
    // Rate Limiting Constants
    // ============================================================================

    public const int RlSlotsPerEpoch = 750;     // ~5 minute epochs

    // ============================================================================
    // Governance Constants
    // ============================================================================

    public const int GovVoteSlots = 518400;      // ~3 days voting
    public const int GovTimelockSlots = 172800;  // ~1 day execution delay
    public const int GovQuorumBps = 1000;        // 10% of LP supply must vote
    public const int GovThresholdBps = 5000;     // 50%+ of votes to pass

    // ============================================================================
    // ML Brain Constants
    // ============================================================================

    public const double MlGamma = 0.9;      // Discount factor
    public const double MlAlpha = 0.1;      // Learning rate
    public const double MlEpsilon = 0.1;    // Exploration rate
    public const int MlNumStates = 27;      // 3^3 states
    public const int MlNumActions = 9;      // 9 possible actions
}

/// <summary>
/// 8-byte instruction discriminators (little-endian)
/// </summary>
public static class Discriminators
{
    // Pool creation
    public static readonly byte[] CreatePool   = new byte[] { 0xf9, 0xe3, 0xa7, 0xc8, 0xd1, 0xe4, 0xb9, 0xf2 };
    public static readonly byte[] CreatePn     = new byte[] { 0x1b, 0x7c, 0xc5, 0xe5, 0xbc, 0x33, 0x9c, 0x27 };
    public static readonly byte[] InitT0V      = new byte[] { 0x9f, 0x4a, 0x3e, 0x0f, 0x0d, 0x3b, 0x8c, 0x5e };
    public static readonly byte[] InitT1V      = new byte[] { 0x8a, 0x5e, 0x2d, 0x3b, 0x1c, 0x9f, 0x4e, 0x7a };
    public static readonly byte[] InitLpMint   = new byte[] { 0xf2, 0xe7, 0xb8, 0xc5, 0xa3, 0xe9, 0xd1, 0xf4 };

    // Swaps
    public static readonly byte[] Swap         = new byte[] { 0xc8, 0x87, 0x75, 0xe1, 0x91, 0x9e, 0xc6, 0x82 };
    public static readonly byte[] SwapT0T1     = new byte[] { 0x2a, 0x4e, 0xf1, 0xe0, 0xb7, 0xf2, 0x2a, 0x64 };
    public static readonly byte[] SwapT1T0     = new byte[] { 0xc8, 0xc4, 0x75, 0xac, 0x1b, 0x13, 0x0e, 0x3a };
    public static readonly byte[] SwapN        = new byte[] { 0xf8, 0xe5, 0xd9, 0xb2, 0xc7, 0xe3, 0xa8, 0xf1 };
    public static readonly byte[] MigT0T1      = new byte[] { 0xd5, 0xe9, 0xb7, 0xc3, 0xa8, 0xf1, 0xe4, 0xd2 };
    public static readonly byte[] MigT1T0      = new byte[] { 0xb8, 0x3d, 0x39, 0x26, 0x94, 0x77, 0x88, 0x18 };

    // Liquidity
    public static readonly byte[] AddLiq       = new byte[] { 0xa9, 0xe5, 0xd1, 0xb3, 0xf8, 0xc4, 0xe7, 0xa2 };
    public static readonly byte[] AddLiq1      = new byte[] { 0xe6, 0x12, 0x2e, 0x3c, 0x4e, 0x8b, 0xc9, 0x51 };
    public static readonly byte[] AddLiqN      = new byte[] { 0xf6, 0xe4, 0xe9, 0xb1, 0xa8, 0xc2, 0xf7, 0xe3 };
    public static readonly byte[] RemLiq       = new byte[] { 0x02, 0xf9, 0xc5, 0x75, 0x2c, 0xbc, 0x54, 0x2e };
    public static readonly byte[] RemLiqN      = new byte[] { 0xb4, 0xb1, 0xe9, 0xd7, 0xc5, 0xa2, 0xe8, 0xb3 };

    // Admin
    public static readonly byte[] SetPause     = new byte[] { 0xc9, 0x6e, 0x0d, 0x7e, 0x2b, 0x76, 0x75, 0xe0 };
    public static readonly byte[] UpdateFee    = new byte[] { 0x4a, 0x1f, 0x9d, 0x7c, 0x5b, 0x2e, 0x3a, 0x8f };
    public static readonly byte[] WithdrawFee  = new byte[] { 0xf8, 0xe7, 0xb1, 0xc8, 0xa2, 0xd3, 0xe5, 0xf9 };
    public static readonly byte[] CommitAmp    = new byte[] { 0xc4, 0xe2, 0xb8, 0xa5, 0xf7, 0xe3, 0xd9, 0xc1 };
    public static readonly byte[] RampAmp      = new byte[] { 0x6a, 0x8e, 0x2d, 0x7b, 0x3f, 0x5e, 0x1c, 0x9a };
    public static readonly byte[] StopRamp     = new byte[] { 0x53, 0x10, 0xa2, 0x15, 0xbb, 0x27, 0x94, 0x3c };
    public static readonly byte[] InitAuth     = new byte[] { 0xf4, 0xf8, 0xe1, 0xb3, 0xc9, 0xa7, 0xe2, 0xf5 };
    public static readonly byte[] ComplAuth    = new byte[] { 0xf5, 0xe1, 0xe9, 0xb7, 0xa4, 0xd2, 0xe8, 0xf6 };
    public static readonly byte[] CancelAuth   = new byte[] { 0xf6, 0xe8, 0xb2, 0xd5, 0xc1, 0xa9, 0xe3, 0xf7 };

    // Farming
    public static readonly byte[] CreateFarm   = new byte[] { 0x5c, 0x5d, 0x1a, 0x2f, 0x8e, 0x0c, 0x7b, 0x6d };
    public static readonly byte[] StakeLp      = new byte[] { 0xf7, 0xe2, 0xb9, 0xb3, 0xa7, 0xe1, 0xd4, 0xf8 };
    public static readonly byte[] UnstakeLp    = new byte[] { 0xbc, 0xf8, 0x34, 0x4e, 0x65, 0xbf, 0x66, 0x41 };
    public static readonly byte[] ClaimFarm    = new byte[] { 0x9b, 0xec, 0xd6, 0xe0, 0xb7, 0x62, 0x75, 0x07 };
    public static readonly byte[] LockLp       = new byte[] { 0xec, 0x8c, 0x02, 0x5f, 0x01, 0x83, 0xfb, 0xfe };
    public static readonly byte[] ClaimUnlp    = new byte[] { 0x1e, 0x8b, 0xe8, 0x5c, 0xf4, 0x93, 0x85, 0xca };

    // Lottery
    public static readonly byte[] CreateLot    = new byte[] { 0x3c, 0x79, 0x72, 0x65, 0x74, 0x74, 0x6f, 0x6c };
    public static readonly byte[] EnterLot     = new byte[] { 0xfc, 0x48, 0xef, 0x4e, 0x3a, 0x38, 0x95, 0xe7 };
    public static readonly byte[] DrawLot      = new byte[] { 0x11, 0xbc, 0x7c, 0x4d, 0x5a, 0x22, 0x61, 0x13 };
    public static readonly byte[] ClaimLot     = new byte[] { 0xf4, 0x3c, 0x9f, 0x15, 0x3f, 0x5e, 0x7b, 0x7e };

    // Registry
    public static readonly byte[] InitReg      = new byte[] { 0x18, 0x07, 0x60, 0xf5, 0xd4, 0xc3, 0xb2, 0xa1 };
    public static readonly byte[] RegPool      = new byte[] { 0x29, 0x18, 0x07, 0xf6, 0xe5, 0xd4, 0xc3, 0xb2 };
    public static readonly byte[] UnregPool    = new byte[] { 0x30, 0x29, 0x18, 0x07, 0xf6, 0xe5, 0xd4, 0xc3 };

    // Oracle
    public static readonly byte[] GetTwap      = new byte[] { 0x01, 0x74, 0x65, 0x67, 0x61, 0x70, 0x77, 0x74 };

    // Circuit Breaker
    public static readonly byte[] SetCb        = new byte[] { 0x01, 0xcb, 0x01, 0xcb, 0x01, 0xcb, 0x01, 0xcb };
    public static readonly byte[] ResetCb      = new byte[] { 0x02, 0xcb, 0x02, 0xcb, 0x02, 0xcb, 0x02, 0xcb };

    // Rate Limiting
    public static readonly byte[] SetRl        = new byte[] { 0x6c, 0x72, 0x01, 0x6c, 0x72, 0x01, 0x6c, 0x72 };

    // Oracle Config
    public static readonly byte[] SetOracle    = new byte[] { 0x04, 0x03, 0x02, 0x01, 0x6c, 0x63, 0x72, 0x6f };

    // Governance
    public static readonly byte[] GovProp      = new byte[] { 0x00, 0x70, 0x6f, 0x72, 0x70, 0x76, 0x6f, 0x67 };
    public static readonly byte[] GovVote      = new byte[] { 0x00, 0x65, 0x74, 0x6f, 0x76, 0x76, 0x6f, 0x67 };
    public static readonly byte[] GovExec      = new byte[] { 0x63, 0x65, 0x78, 0x65, 0x76, 0x6f, 0x67, 0x00 };
    public static readonly byte[] GovCncl      = new byte[] { 0x6c, 0x63, 0x6e, 0x63, 0x76, 0x6f, 0x67, 0x00 };

    // Orderbook
    public static readonly byte[] InitBook     = new byte[] { 0x6b, 0x6f, 0x6f, 0x62, 0x74, 0x69, 0x6e, 0x69 };
    public static readonly byte[] PlaceOrd     = new byte[] { 0x64, 0x72, 0x6f, 0x65, 0x63, 0x61, 0x6c, 0x70 };
    public static readonly byte[] CancelOrd    = new byte[] { 0x72, 0x6f, 0x6c, 0x65, 0x63, 0x6e, 0x61, 0x63 };
    public static readonly byte[] FillOrd      = new byte[] { 0x65, 0x64, 0x72, 0x6f, 0x6c, 0x6c, 0x69, 0x66 };

    // Concentrated Liquidity
    public static readonly byte[] InitClPl     = new byte[] { 0x01, 0x01, 0x6c, 0x6f, 0x6f, 0x70, 0x6c, 0x63 };
    public static readonly byte[] ClMint       = new byte[] { 0x01, 0x01, 0x74, 0x6e, 0x69, 0x6d, 0x6c, 0x63 };
    public static readonly byte[] ClBurn       = new byte[] { 0x01, 0x01, 0x6e, 0x72, 0x75, 0x62, 0x6c, 0x63 };
    public static readonly byte[] ClCollect    = new byte[] { 0x63, 0x65, 0x6c, 0x6c, 0x6f, 0x63, 0x6c, 0x63 };
    public static readonly byte[] ClSwap       = new byte[] { 0x01, 0x01, 0x70, 0x61, 0x77, 0x73, 0x6c, 0x63 };

    // Flash Loans
    public static readonly byte[] FlashLoan    = new byte[] { 0x61, 0x6f, 0x6c, 0x68, 0x73, 0x61, 0x6c, 0x66 };
    public static readonly byte[] FlashRepay   = new byte[] { 0x70, 0x65, 0x72, 0x68, 0x73, 0x61, 0x6c, 0x66 };

    // Multi-hop
    public static readonly byte[] MultiHop     = new byte[] { 0x70, 0x6f, 0x68, 0x69, 0x74, 0x6c, 0x75, 0x6d };

    // ML Brain
    public static readonly byte[] InitMl       = new byte[] { 0x72, 0x62, 0x6c, 0x6d, 0x74, 0x69, 0x6e, 0x69 };
    public static readonly byte[] CfgMl        = new byte[] { 0x61, 0x72, 0x62, 0x6c, 0x6d, 0x67, 0x66, 0x63 };
    public static readonly byte[] TrainMl      = new byte[] { 0x00, 0x6c, 0x6d, 0x6e, 0x69, 0x61, 0x72, 0x74 };
    public static readonly byte[] ApplyMl      = new byte[] { 0x00, 0x6c, 0x6d, 0x79, 0x6c, 0x70, 0x70, 0x61 };
    public static readonly byte[] LogMl        = new byte[] { 0x61, 0x74, 0x73, 0x6c, 0x6d, 0x67, 0x6f, 0x6c };

    // Transfer Hook
    public static readonly byte[] ThExec       = new byte[] { 0x69, 0x25, 0x65, 0xc5, 0x4b, 0xfb, 0x66, 0x1a };
    public static readonly byte[] ThInit       = new byte[] { 0x2b, 0x22, 0x0d, 0x31, 0xa7, 0x58, 0xeb, 0xeb };
}

/// <summary>
/// Account type discriminators (8-byte ASCII strings)
/// </summary>
public static class AccountDiscriminators
{
    public static readonly byte[] Pool      = "POOLSWAP"u8.ToArray();  // 0x504f4f4c53574150
    public static readonly byte[] NPool     = "NPOOLSWA"u8.ToArray();  // 0x4e504f4f4c535741
    public static readonly byte[] Farm      = "FARMSWAP"u8.ToArray();  // 0x4641524d53574150
    public static readonly byte[] UserFarm  = "UFARMSWA"u8.ToArray();  // 0x554641524d535741
    public static readonly byte[] Lottery   = "LOTTERY!"u8.ToArray();  // 0x4c4f545445525921
    public static readonly byte[] LotEntry  = "LOTENTRY"u8.ToArray();  // 0x4c4f54454e545259
    public static readonly byte[] Registry  = "REGISTRY"u8.ToArray();  // 0x5245474953545259
    public static readonly byte[] MlBrain   = "MLBRAIN!"u8.ToArray();  // 0x4d4c425241494e21
    public static readonly byte[] ClPool    = "CLPOOL!!"u8.ToArray();
    public static readonly byte[] ClPos     = "CLPOSIT!"u8.ToArray();
    public static readonly byte[] Book      = "ORDERBOK"u8.ToArray();
    public static readonly byte[] AiFee     = "AIFEE!!!"u8.ToArray();
    public static readonly byte[] ThMeta    = "THMETA!!"u8.ToArray();
    public static readonly byte[] GovProp   = "GOVPROP!"u8.ToArray();
    public static readonly byte[] GovVote   = "GOVVOTE!"u8.ToArray();
}

/// <summary>
/// Error codes returned by the AeX402 program
/// </summary>
public enum AeX402Error
{
    Paused = 6000,
    InvalidAmp = 6001,
    MathOverflow = 6002,
    ZeroAmount = 6003,
    SlippageExceeded = 6004,
    InvalidInvariant = 6005,
    InsufficientLiquidity = 6006,
    VaultMismatch = 6007,
    Expired = 6008,
    AlreadyInitialized = 6009,
    Unauthorized = 6010,
    RampConstraint = 6011,
    Locked = 6012,
    FarmingError = 6013,
    InvalidOwner = 6014,
    InvalidDiscriminator = 6015,
    CpiFailed = 6016,
    Full = 6017,
    CircuitBreaker = 6018,
    OracleError = 6019,
    RateLimit = 6020,
    GovernanceError = 6021,
    OrderError = 6022,
    TickError = 6023,
    RangeError = 6024,
    FlashError = 6025,
    Cooldown = 6026,
    MevProtection = 6027,
    StaleData = 6028,
    BiasError = 6029,
    DurationError = 6030
}

/// <summary>
/// Human-readable error messages
/// </summary>
public static class ErrorMessages
{
    private static readonly Dictionary<AeX402Error, string> Messages = new()
    {
        [AeX402Error.Paused] = "Pool is paused",
        [AeX402Error.InvalidAmp] = "Invalid amplification coefficient",
        [AeX402Error.MathOverflow] = "Math overflow",
        [AeX402Error.ZeroAmount] = "Zero amount",
        [AeX402Error.SlippageExceeded] = "Slippage exceeded",
        [AeX402Error.InvalidInvariant] = "Invalid invariant or PDA mismatch",
        [AeX402Error.InsufficientLiquidity] = "Insufficient liquidity",
        [AeX402Error.VaultMismatch] = "Vault mismatch",
        [AeX402Error.Expired] = "Expired or ended",
        [AeX402Error.AlreadyInitialized] = "Already initialized",
        [AeX402Error.Unauthorized] = "Unauthorized",
        [AeX402Error.RampConstraint] = "Ramp constraint violated",
        [AeX402Error.Locked] = "Tokens are locked",
        [AeX402Error.FarmingError] = "Farming error",
        [AeX402Error.InvalidOwner] = "Invalid account owner",
        [AeX402Error.InvalidDiscriminator] = "Invalid account discriminator",
        [AeX402Error.CpiFailed] = "CPI call failed",
        [AeX402Error.Full] = "Orderbook/registry is full",
        [AeX402Error.CircuitBreaker] = "Circuit breaker triggered",
        [AeX402Error.OracleError] = "Oracle price validation failed",
        [AeX402Error.RateLimit] = "Rate limit exceeded",
        [AeX402Error.GovernanceError] = "Governance error",
        [AeX402Error.OrderError] = "Orderbook error",
        [AeX402Error.TickError] = "Invalid tick",
        [AeX402Error.RangeError] = "Invalid price range",
        [AeX402Error.FlashError] = "Flash loan error",
        [AeX402Error.Cooldown] = "Cooldown period not elapsed",
        [AeX402Error.MevProtection] = "MEV protection triggered",
        [AeX402Error.StaleData] = "Stale data",
        [AeX402Error.BiasError] = "ML bias error",
        [AeX402Error.DurationError] = "Invalid duration"
    };

    public static string GetMessage(AeX402Error error) =>
        Messages.TryGetValue(error, out var msg) ? msg : $"Unknown error: {(int)error}";

    public static string GetMessage(int errorCode) =>
        Enum.IsDefined(typeof(AeX402Error), errorCode)
            ? GetMessage((AeX402Error)errorCode)
            : $"Unknown error: {errorCode}";
}

/// <summary>
/// TWAP window periods for oracle queries
/// </summary>
public enum TwapWindow : byte
{
    Hour1 = 0,
    Hour4 = 1,
    Hour24 = 2,
    Day7 = 3
}

/// <summary>
/// Governance proposal types
/// </summary>
public enum ProposalType : byte
{
    FeeChange = 1,
    AmpChange = 2,
    AdminFee = 3,
    Pause = 4,
    Authority = 5
}

/// <summary>
/// Governance proposal status
/// </summary>
public enum ProposalStatus : byte
{
    Voting = 0,
    Passed = 1,
    Rejected = 2,
    Executed = 3,
    Cancelled = 4
}

/// <summary>
/// ML action codes
/// </summary>
public enum MlAction : byte
{
    Hold = 0,
    FeeUp = 1,
    FeeDown = 2,
    AmpUp = 3,
    AmpDown = 4,
    FarmUp = 5,
    FarmDown = 6,
    LotUp = 7,
    LotDown = 8
}
