using Solnet.Wallet;

namespace AeX402;

/// <summary>
/// OHLCV Candle - 12 bytes, delta-encoded
/// </summary>
public readonly struct Candle
{
    /// <summary>Base price (scaled 1e6)</summary>
    public uint Open { get; init; }

    /// <summary>High delta (High = Open + HighD)</summary>
    public ushort HighD { get; init; }

    /// <summary>Low delta (Low = Open - LowD)</summary>
    public ushort LowD { get; init; }

    /// <summary>Close delta signed (Close = Open + CloseD)</summary>
    public short CloseD { get; init; }

    /// <summary>Volume in 1e9 units</summary>
    public ushort Volume { get; init; }

    /// <summary>Decoded high price</summary>
    public uint High => Open + HighD;

    /// <summary>Decoded low price</summary>
    public uint Low => Open - LowD;

    /// <summary>Decoded close price</summary>
    public uint Close => (uint)(Open + CloseD);

    /// <summary>Open price as decimal (divided by 1e6)</summary>
    public decimal OpenPrice => Open / 1_000_000m;

    /// <summary>High price as decimal (divided by 1e6)</summary>
    public decimal HighPrice => High / 1_000_000m;

    /// <summary>Low price as decimal (divided by 1e6)</summary>
    public decimal LowPrice => Low / 1_000_000m;

    /// <summary>Close price as decimal (divided by 1e6)</summary>
    public decimal ClosePrice => Close / 1_000_000m;
}

/// <summary>
/// Decoded candle with all values computed
/// </summary>
public readonly struct CandleDecoded
{
    public decimal Open { get; init; }
    public decimal High { get; init; }
    public decimal Low { get; init; }
    public decimal Close { get; init; }
    public ulong Volume { get; init; }

    public static CandleDecoded FromCandle(Candle candle) => new()
    {
        Open = candle.OpenPrice,
        High = candle.HighPrice,
        Low = candle.LowPrice,
        Close = candle.ClosePrice,
        Volume = candle.Volume
    };
}

/// <summary>
/// 2-token AeX402 Pool state - matches C struct (1024 bytes)
/// </summary>
public class Pool
{
    /// <summary>8-byte discriminator "POOLSWAP"</summary>
    public byte[] Discriminator { get; init; } = new byte[8];

    /// <summary>Pool authority</summary>
    public PublicKey Authority { get; init; } = default!;

    /// <summary>Token 0 mint</summary>
    public PublicKey Mint0 { get; init; } = default!;

    /// <summary>Token 1 mint</summary>
    public PublicKey Mint1 { get; init; } = default!;

    /// <summary>Token 0 vault</summary>
    public PublicKey Vault0 { get; init; } = default!;

    /// <summary>Token 1 vault</summary>
    public PublicKey Vault1 { get; init; } = default!;

    /// <summary>LP token mint</summary>
    public PublicKey LpMint { get; init; } = default!;

    /// <summary>Current amplification coefficient</summary>
    public ulong Amp { get; init; }

    /// <summary>Initial amp for ramping</summary>
    public ulong InitAmp { get; init; }

    /// <summary>Target amp for ramping</summary>
    public ulong TargetAmp { get; init; }

    /// <summary>Ramp start timestamp</summary>
    public long RampStart { get; init; }

    /// <summary>Ramp stop timestamp</summary>
    public long RampStop { get; init; }

    /// <summary>Swap fee in basis points</summary>
    public ulong FeeBps { get; init; }

    /// <summary>Admin fee percentage (0-100)</summary>
    public ulong AdminFeePct { get; init; }

    /// <summary>Token 0 balance</summary>
    public ulong Balance0 { get; init; }

    /// <summary>Token 1 balance</summary>
    public ulong Balance1 { get; init; }

    /// <summary>Total LP token supply</summary>
    public ulong LpSupply { get; init; }

    /// <summary>Accumulated admin fees for token 0</summary>
    public ulong AdminFee0 { get; init; }

    /// <summary>Accumulated admin fees for token 1</summary>
    public ulong AdminFee1 { get; init; }

    /// <summary>Token 0 volume</summary>
    public ulong Volume0 { get; init; }

    /// <summary>Token 1 volume</summary>
    public ulong Volume1 { get; init; }

    /// <summary>Pool paused state</summary>
    public bool Paused { get; init; }

    /// <summary>Pool PDA bump seed</summary>
    public byte Bump { get; init; }

    /// <summary>Vault 0 bump seed</summary>
    public byte Vault0Bump { get; init; }

    /// <summary>Vault 1 bump seed</summary>
    public byte Vault1Bump { get; init; }

    /// <summary>LP mint bump seed</summary>
    public byte LpMintBump { get; init; }

    /// <summary>Pending authority for 2-step transfer</summary>
    public PublicKey PendingAuth { get; init; } = default!;

    /// <summary>Authority transfer initiation timestamp</summary>
    public long AuthTime { get; init; }

    /// <summary>Pending amp for timelock</summary>
    public ulong PendingAmp { get; init; }

    /// <summary>Amp commit timestamp</summary>
    public long AmpTime { get; init; }

    // Analytics section

    /// <summary>Total swap count</summary>
    public ulong TradeCount { get; init; }

    /// <summary>Sum of trade sizes</summary>
    public ulong TradeSum { get; init; }

    /// <summary>All-time max price (scaled 1e6)</summary>
    public uint MaxPrice { get; init; }

    /// <summary>All-time min price (scaled 1e6)</summary>
    public uint MinPrice { get; init; }

    /// <summary>Last updated hour slot</summary>
    public uint HourSlot { get; init; }

    /// <summary>Last updated day slot</summary>
    public uint DaySlot { get; init; }

    /// <summary>Current hour index 0-23</summary>
    public byte HourIdx { get; init; }

    /// <summary>Current day index 0-6</summary>
    public byte DayIdx { get; init; }

    /// <summary>Bloom filter for unique traders</summary>
    public byte[] Bloom { get; init; } = new byte[Constants.BloomSize];

    /// <summary>24 hourly OHLCV candles</summary>
    public Candle[] HourlyCandles { get; init; } = new Candle[Constants.Ohlcv24h];

    /// <summary>7 daily OHLCV candles</summary>
    public Candle[] DailyCandles { get; init; } = new Candle[Constants.Ohlcv7d];

    /// <summary>Total volume (sum of both tokens)</summary>
    public ulong TotalVolume => Volume0 + Volume1;

    /// <summary>Average trade size</summary>
    public decimal AverageTradeSize => TradeCount > 0 ? (decimal)TradeSum / TradeCount : 0;
}

/// <summary>
/// N-token pool state (2-8 tokens) - matches C struct (2048 bytes)
/// </summary>
public class NPool
{
    /// <summary>8-byte discriminator "NPOOLSWA"</summary>
    public byte[] Discriminator { get; init; } = new byte[8];

    /// <summary>Pool authority</summary>
    public PublicKey Authority { get; init; } = default!;

    /// <summary>Number of tokens (2-8)</summary>
    public byte NTokens { get; init; }

    /// <summary>Pool paused state</summary>
    public bool Paused { get; init; }

    /// <summary>Pool PDA bump seed</summary>
    public byte Bump { get; init; }

    /// <summary>Amplification coefficient</summary>
    public ulong Amp { get; init; }

    /// <summary>Swap fee in basis points</summary>
    public ulong FeeBps { get; init; }

    /// <summary>Admin fee percentage (0-100)</summary>
    public ulong AdminFeePct { get; init; }

    /// <summary>Total LP token supply</summary>
    public ulong LpSupply { get; init; }

    /// <summary>Token mints (8 slots, use NTokens for actual count)</summary>
    public PublicKey[] Mints { get; init; } = new PublicKey[Constants.MaxTokens];

    /// <summary>Token vaults (8 slots)</summary>
    public PublicKey[] Vaults { get; init; } = new PublicKey[Constants.MaxTokens];

    /// <summary>LP token mint</summary>
    public PublicKey LpMint { get; init; } = default!;

    /// <summary>Token balances (8 slots)</summary>
    public ulong[] Balances { get; init; } = new ulong[Constants.MaxTokens];

    /// <summary>Admin fees per token (8 slots)</summary>
    public ulong[] AdminFees { get; init; } = new ulong[Constants.MaxTokens];

    /// <summary>Cumulative volume (scaled 1e9)</summary>
    public ulong TotalVolume { get; init; }

    /// <summary>Total number of swaps</summary>
    public ulong TradeCount { get; init; }

    /// <summary>Slot of last trade</summary>
    public ulong LastTradeSlot { get; init; }
}

/// <summary>
/// Farming state - matches C struct
/// </summary>
public class Farm
{
    /// <summary>8-byte discriminator "FARMSWAP"</summary>
    public byte[] Discriminator { get; init; } = new byte[8];

    /// <summary>Associated pool</summary>
    public PublicKey Pool { get; init; } = default!;

    /// <summary>Reward token mint</summary>
    public PublicKey RewardMint { get; init; } = default!;

    /// <summary>Reward rate per second</summary>
    public ulong RewardRate { get; init; }

    /// <summary>Farming start timestamp</summary>
    public long StartTime { get; init; }

    /// <summary>Farming end timestamp</summary>
    public long EndTime { get; init; }

    /// <summary>Total LP tokens staked</summary>
    public ulong TotalStaked { get; init; }

    /// <summary>Accumulated reward per share (scaled 1e12)</summary>
    public ulong AccReward { get; init; }

    /// <summary>Last reward update timestamp</summary>
    public long LastUpdate { get; init; }
}

/// <summary>
/// User farming position - matches C struct
/// </summary>
public class UserFarm
{
    /// <summary>8-byte discriminator "UFARMSWA"</summary>
    public byte[] Discriminator { get; init; } = new byte[8];

    /// <summary>Position owner</summary>
    public PublicKey Owner { get; init; } = default!;

    /// <summary>Associated farm</summary>
    public PublicKey Farm { get; init; } = default!;

    /// <summary>Staked LP tokens</summary>
    public ulong Staked { get; init; }

    /// <summary>Reward debt for calculations</summary>
    public ulong RewardDebt { get; init; }

    /// <summary>Lock end timestamp (0 if not locked)</summary>
    public long LockEnd { get; init; }

    /// <summary>Whether position is currently locked</summary>
    public bool IsLocked(DateTimeOffset now) => LockEnd > now.ToUnixTimeSeconds();
}

/// <summary>
/// Lottery state - matches C struct
/// </summary>
public class Lottery
{
    /// <summary>8-byte discriminator "LOTTERY!"</summary>
    public byte[] Discriminator { get; init; } = new byte[8];

    /// <summary>Associated pool</summary>
    public PublicKey Pool { get; init; } = default!;

    /// <summary>Lottery authority</summary>
    public PublicKey Authority { get; init; } = default!;

    /// <summary>Vault holding LP tokens for prizes</summary>
    public PublicKey LotteryVault { get; init; } = default!;

    /// <summary>LP tokens required per ticket</summary>
    public ulong TicketPrice { get; init; }

    /// <summary>Total tickets sold</summary>
    public ulong TotalTickets { get; init; }

    /// <summary>Total prize in LP tokens</summary>
    public ulong PrizePool { get; init; }

    /// <summary>Lottery end timestamp</summary>
    public long EndTime { get; init; }

    /// <summary>Winning ticket number (set after draw)</summary>
    public ulong WinningTicket { get; init; }

    /// <summary>Whether lottery has been drawn</summary>
    public bool Drawn { get; init; }

    /// <summary>Whether prize has been claimed</summary>
    public bool Claimed { get; init; }

    /// <summary>Whether lottery has ended</summary>
    public bool HasEnded(DateTimeOffset now) => EndTime <= now.ToUnixTimeSeconds();

    /// <summary>Whether lottery is claimable</summary>
    public bool IsClaimable => Drawn && !Claimed;
}

/// <summary>
/// User lottery entry - matches C struct
/// </summary>
public class LotteryEntry
{
    /// <summary>8-byte discriminator "LOTENTRY"</summary>
    public byte[] Discriminator { get; init; } = new byte[8];

    /// <summary>Entry owner</summary>
    public PublicKey Owner { get; init; } = default!;

    /// <summary>Associated lottery</summary>
    public PublicKey Lottery { get; init; } = default!;

    /// <summary>First ticket number</summary>
    public ulong TicketStart { get; init; }

    /// <summary>Number of tickets</summary>
    public ulong TicketCount { get; init; }

    /// <summary>Last ticket number (exclusive)</summary>
    public ulong TicketEnd => TicketStart + TicketCount;

    /// <summary>Check if this entry contains the winning ticket</summary>
    public bool IsWinner(ulong winningTicket) =>
        winningTicket >= TicketStart && winningTicket < TicketEnd;
}

/// <summary>
/// Pool registry for enumeration
/// </summary>
public class Registry
{
    /// <summary>8-byte discriminator "REGISTRY"</summary>
    public byte[] Discriminator { get; init; } = new byte[8];

    /// <summary>Registry authority</summary>
    public PublicKey Authority { get; init; } = default!;

    /// <summary>Pending authority for transfer</summary>
    public PublicKey PendingAuth { get; init; } = default!;

    /// <summary>Authority transfer timestamp</summary>
    public long AuthTime { get; init; }

    /// <summary>Number of registered pools</summary>
    public uint Count { get; init; }

    /// <summary>Registered pool addresses</summary>
    public PublicKey[] Pools { get; init; } = Array.Empty<PublicKey>();
}

/// <summary>
/// TWAP oracle result
/// </summary>
public readonly struct TwapResult
{
    /// <summary>Price scaled 1e6</summary>
    public uint Price { get; init; }

    /// <summary>Number of candles used</summary>
    public ushort Samples { get; init; }

    /// <summary>Confidence 0-10000 (0-100%)</summary>
    public ushort Confidence { get; init; }

    /// <summary>Price as decimal</summary>
    public decimal PriceDecimal => Price / 1_000_000m;

    /// <summary>Confidence as percentage</summary>
    public decimal ConfidencePercent => Confidence / 100m;

    /// <summary>Decode from u64 return value</summary>
    public static TwapResult Decode(ulong encoded)
    {
        return new TwapResult
        {
            Price = (uint)(encoded & 0xFFFFFFFF),
            Samples = (ushort)((encoded >> 32) & 0xFFFF),
            Confidence = (ushort)((encoded >> 48) & 0xFFFF)
        };
    }
}

/// <summary>
/// Governance proposal account
/// </summary>
public class GovProposal
{
    /// <summary>8-byte discriminator "GOVPROP!"</summary>
    public byte[] Discriminator { get; init; } = new byte[8];

    /// <summary>Pool this proposal is for</summary>
    public PublicKey Pool { get; init; } = default!;

    /// <summary>Who created the proposal</summary>
    public PublicKey Proposer { get; init; } = default!;

    /// <summary>Proposal type</summary>
    public ProposalType PropType { get; init; }

    /// <summary>Current status</summary>
    public ProposalStatus Status { get; init; }

    /// <summary>New value (fee_bps, amp, etc.)</summary>
    public ulong Value { get; init; }

    /// <summary>LP tokens voted for</summary>
    public ulong VotesFor { get; init; }

    /// <summary>LP tokens voted against</summary>
    public ulong VotesAgainst { get; init; }

    /// <summary>Total LP supply at proposal creation</summary>
    public ulong LpSnapshot { get; init; }

    /// <summary>When voting started (slot)</summary>
    public long StartSlot { get; init; }

    /// <summary>When voting ends (slot)</summary>
    public long EndSlot { get; init; }

    /// <summary>Earliest execution slot (after timelock)</summary>
    public long ExecAfter { get; init; }

    /// <summary>Short description</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Total votes cast</summary>
    public ulong TotalVotes => VotesFor + VotesAgainst;

    /// <summary>Vote approval percentage (0-100)</summary>
    public decimal ApprovalPercent => TotalVotes > 0 ? (decimal)VotesFor * 100 / TotalVotes : 0;

    /// <summary>Whether quorum is reached</summary>
    public bool HasQuorum => TotalVotes >= LpSnapshot * Constants.GovQuorumBps / 10000;
}

/// <summary>
/// User vote record
/// </summary>
public class GovVote
{
    /// <summary>8-byte discriminator "GOVVOTE!"</summary>
    public byte[] Discriminator { get; init; } = new byte[8];

    /// <summary>Which proposal</summary>
    public PublicKey Proposal { get; init; } = default!;

    /// <summary>Who voted</summary>
    public PublicKey Voter { get; init; } = default!;

    /// <summary>LP tokens used to vote</summary>
    public ulong Amount { get; init; }

    /// <summary>Vote direction</summary>
    public bool VoteFor { get; init; }
}
