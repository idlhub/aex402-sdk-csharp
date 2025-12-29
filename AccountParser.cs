using Solnet.Wallet;

namespace AeX402;

/// <summary>
/// Binary parser for AeX402 account data.
/// Uses Span&lt;byte&gt; for efficient zero-copy parsing.
/// </summary>
public static class AccountParser
{
    // ============================================================================
    // Low-level reading helpers
    // ============================================================================

    private static byte ReadU8(ReadOnlySpan<byte> data, ref int offset)
    {
        var value = data[offset];
        offset += 1;
        return value;
    }

    private static ushort ReadU16(ReadOnlySpan<byte> data, ref int offset)
    {
        var value = BitConverter.ToUInt16(data.Slice(offset, 2));
        offset += 2;
        return value;
    }

    private static short ReadI16(ReadOnlySpan<byte> data, ref int offset)
    {
        var value = BitConverter.ToInt16(data.Slice(offset, 2));
        offset += 2;
        return value;
    }

    private static uint ReadU32(ReadOnlySpan<byte> data, ref int offset)
    {
        var value = BitConverter.ToUInt32(data.Slice(offset, 4));
        offset += 4;
        return value;
    }

    private static ulong ReadU64(ReadOnlySpan<byte> data, ref int offset)
    {
        var value = BitConverter.ToUInt64(data.Slice(offset, 8));
        offset += 8;
        return value;
    }

    private static long ReadI64(ReadOnlySpan<byte> data, ref int offset)
    {
        var value = BitConverter.ToInt64(data.Slice(offset, 8));
        offset += 8;
        return value;
    }

    private static PublicKey ReadPubkey(ReadOnlySpan<byte> data, ref int offset)
    {
        var key = new PublicKey(data.Slice(offset, 32).ToArray());
        offset += 32;
        return key;
    }

    private static byte[] ReadBytes(ReadOnlySpan<byte> data, int length, ref int offset)
    {
        var bytes = data.Slice(offset, length).ToArray();
        offset += length;
        return bytes;
    }

    private static Candle ReadCandle(ReadOnlySpan<byte> data, ref int offset)
    {
        return new Candle
        {
            Open = ReadU32(data, ref offset),
            HighD = ReadU16(data, ref offset),
            LowD = ReadU16(data, ref offset),
            CloseD = ReadI16(data, ref offset),
            Volume = ReadU16(data, ref offset)
        };
    }

    private static bool ValidateDiscriminator(ReadOnlySpan<byte> data, ReadOnlySpan<byte> expected)
    {
        if (data.Length < 8) return false;
        return data.Slice(0, 8).SequenceEqual(expected);
    }

    // ============================================================================
    // Pool Parsing
    // ============================================================================

    /// <summary>
    /// Parse a 2-token Pool account from raw bytes.
    /// </summary>
    /// <param name="data">Raw account data</param>
    /// <returns>Parsed Pool or null if invalid</returns>
    public static Pool? ParsePool(ReadOnlySpan<byte> data)
    {
        if (data.Length < 900) return null;
        if (!ValidateDiscriminator(data, AccountDiscriminators.Pool)) return null;

        int offset = 0;

        var discriminator = ReadBytes(data, 8, ref offset);

        // Pubkeys (6 * 32 = 192 bytes)
        var authority = ReadPubkey(data, ref offset);
        var mint0 = ReadPubkey(data, ref offset);
        var mint1 = ReadPubkey(data, ref offset);
        var vault0 = ReadPubkey(data, ref offset);
        var vault1 = ReadPubkey(data, ref offset);
        var lpMint = ReadPubkey(data, ref offset);

        // Amp fields (5 * 8 = 40 bytes)
        var amp = ReadU64(data, ref offset);
        var initAmp = ReadU64(data, ref offset);
        var targetAmp = ReadU64(data, ref offset);
        var rampStart = ReadI64(data, ref offset);
        var rampStop = ReadI64(data, ref offset);

        // Fee fields (2 * 8 = 16 bytes)
        var feeBps = ReadU64(data, ref offset);
        var adminFeePct = ReadU64(data, ref offset);

        // Balance fields (5 * 8 = 40 bytes)
        var bal0 = ReadU64(data, ref offset);
        var bal1 = ReadU64(data, ref offset);
        var lpSupply = ReadU64(data, ref offset);
        var adminFee0 = ReadU64(data, ref offset);
        var adminFee1 = ReadU64(data, ref offset);

        // Volume fields (2 * 8 = 16 bytes)
        var vol0 = ReadU64(data, ref offset);
        var vol1 = ReadU64(data, ref offset);

        // Flags (5 bytes + 3 padding)
        var paused = ReadU8(data, ref offset) != 0;
        var bump = ReadU8(data, ref offset);
        var vault0Bump = ReadU8(data, ref offset);
        var vault1Bump = ReadU8(data, ref offset);
        var lpMintBump = ReadU8(data, ref offset);
        offset += 3; // _pad[3]

        // Pending authority (32 + 8 = 40 bytes)
        var pendingAuth = ReadPubkey(data, ref offset);
        var authTime = ReadI64(data, ref offset);

        // Pending amp (8 + 8 = 16 bytes)
        var pendingAmp = ReadU64(data, ref offset);
        var ampTime = ReadI64(data, ref offset);

        // Analytics section
        var tradeCount = ReadU64(data, ref offset);
        var tradeSum = ReadU64(data, ref offset);
        var maxPrice = ReadU32(data, ref offset);
        var minPrice = ReadU32(data, ref offset);
        var hourSlot = ReadU32(data, ref offset);
        var daySlot = ReadU32(data, ref offset);
        var hourIdx = ReadU8(data, ref offset);
        var dayIdx = ReadU8(data, ref offset);
        offset += 6; // _pad2[6]

        // Bloom filter (128 bytes)
        var bloom = ReadBytes(data, Constants.BloomSize, ref offset);

        // Hourly candles (24 * 12 = 288 bytes)
        var hourlyCandles = new Candle[Constants.Ohlcv24h];
        for (int i = 0; i < Constants.Ohlcv24h; i++)
        {
            hourlyCandles[i] = ReadCandle(data, ref offset);
        }

        // Daily candles (7 * 12 = 84 bytes)
        var dailyCandles = new Candle[Constants.Ohlcv7d];
        for (int i = 0; i < Constants.Ohlcv7d; i++)
        {
            dailyCandles[i] = ReadCandle(data, ref offset);
        }

        return new Pool
        {
            Discriminator = discriminator,
            Authority = authority,
            Mint0 = mint0,
            Mint1 = mint1,
            Vault0 = vault0,
            Vault1 = vault1,
            LpMint = lpMint,
            Amp = amp,
            InitAmp = initAmp,
            TargetAmp = targetAmp,
            RampStart = rampStart,
            RampStop = rampStop,
            FeeBps = feeBps,
            AdminFeePct = adminFeePct,
            Balance0 = bal0,
            Balance1 = bal1,
            LpSupply = lpSupply,
            AdminFee0 = adminFee0,
            AdminFee1 = adminFee1,
            Volume0 = vol0,
            Volume1 = vol1,
            Paused = paused,
            Bump = bump,
            Vault0Bump = vault0Bump,
            Vault1Bump = vault1Bump,
            LpMintBump = lpMintBump,
            PendingAuth = pendingAuth,
            AuthTime = authTime,
            PendingAmp = pendingAmp,
            AmpTime = ampTime,
            TradeCount = tradeCount,
            TradeSum = tradeSum,
            MaxPrice = maxPrice,
            MinPrice = minPrice,
            HourSlot = hourSlot,
            DaySlot = daySlot,
            HourIdx = hourIdx,
            DayIdx = dayIdx,
            Bloom = bloom,
            HourlyCandles = hourlyCandles,
            DailyCandles = dailyCandles
        };
    }

    /// <summary>
    /// Parse a 2-token Pool account from byte array.
    /// </summary>
    public static Pool? ParsePool(byte[] data) => ParsePool(data.AsSpan());

    // ============================================================================
    // NPool Parsing
    // ============================================================================

    /// <summary>
    /// Parse an N-token Pool account from raw bytes.
    /// </summary>
    public static NPool? ParseNPool(ReadOnlySpan<byte> data)
    {
        if (data.Length < 800) return null;
        if (!ValidateDiscriminator(data, AccountDiscriminators.NPool)) return null;

        int offset = 0;

        var discriminator = ReadBytes(data, 8, ref offset);
        var authority = ReadPubkey(data, ref offset);

        var nTokens = ReadU8(data, ref offset);
        var paused = ReadU8(data, ref offset) != 0;
        var bump = ReadU8(data, ref offset);
        offset += 5; // _pad[5]

        var amp = ReadU64(data, ref offset);
        var feeBps = ReadU64(data, ref offset);
        var adminFeePct = ReadU64(data, ref offset);
        var lpSupply = ReadU64(data, ref offset);

        // Mints (8 * 32 = 256 bytes)
        var mints = new PublicKey[Constants.MaxTokens];
        for (int i = 0; i < Constants.MaxTokens; i++)
        {
            mints[i] = ReadPubkey(data, ref offset);
        }

        // Vaults (8 * 32 = 256 bytes)
        var vaults = new PublicKey[Constants.MaxTokens];
        for (int i = 0; i < Constants.MaxTokens; i++)
        {
            vaults[i] = ReadPubkey(data, ref offset);
        }

        var lpMint = ReadPubkey(data, ref offset);

        // Balances (8 * 8 = 64 bytes)
        var balances = new ulong[Constants.MaxTokens];
        for (int i = 0; i < Constants.MaxTokens; i++)
        {
            balances[i] = ReadU64(data, ref offset);
        }

        // Admin fees (8 * 8 = 64 bytes)
        var adminFees = new ulong[Constants.MaxTokens];
        for (int i = 0; i < Constants.MaxTokens; i++)
        {
            adminFees[i] = ReadU64(data, ref offset);
        }

        var totalVolume = ReadU64(data, ref offset);
        var tradeCount = ReadU64(data, ref offset);
        var lastTradeSlot = ReadU64(data, ref offset);

        return new NPool
        {
            Discriminator = discriminator,
            Authority = authority,
            NTokens = nTokens,
            Paused = paused,
            Bump = bump,
            Amp = amp,
            FeeBps = feeBps,
            AdminFeePct = adminFeePct,
            LpSupply = lpSupply,
            Mints = mints,
            Vaults = vaults,
            LpMint = lpMint,
            Balances = balances,
            AdminFees = adminFees,
            TotalVolume = totalVolume,
            TradeCount = tradeCount,
            LastTradeSlot = lastTradeSlot
        };
    }

    /// <summary>
    /// Parse an N-token Pool account from byte array.
    /// </summary>
    public static NPool? ParseNPool(byte[] data) => ParseNPool(data.AsSpan());

    // ============================================================================
    // Farm Parsing
    // ============================================================================

    /// <summary>
    /// Parse a Farm account from raw bytes.
    /// </summary>
    public static Farm? ParseFarm(ReadOnlySpan<byte> data)
    {
        if (data.Length < 120) return null;
        if (!ValidateDiscriminator(data, AccountDiscriminators.Farm)) return null;

        int offset = 0;

        var discriminator = ReadBytes(data, 8, ref offset);
        var pool = ReadPubkey(data, ref offset);
        var rewardMint = ReadPubkey(data, ref offset);
        var rewardRate = ReadU64(data, ref offset);
        var startTime = ReadI64(data, ref offset);
        var endTime = ReadI64(data, ref offset);
        var totalStaked = ReadU64(data, ref offset);
        var accReward = ReadU64(data, ref offset);
        var lastUpdate = ReadI64(data, ref offset);

        return new Farm
        {
            Discriminator = discriminator,
            Pool = pool,
            RewardMint = rewardMint,
            RewardRate = rewardRate,
            StartTime = startTime,
            EndTime = endTime,
            TotalStaked = totalStaked,
            AccReward = accReward,
            LastUpdate = lastUpdate
        };
    }

    /// <summary>
    /// Parse a Farm account from byte array.
    /// </summary>
    public static Farm? ParseFarm(byte[] data) => ParseFarm(data.AsSpan());

    // ============================================================================
    // UserFarm Parsing
    // ============================================================================

    /// <summary>
    /// Parse a UserFarm account from raw bytes.
    /// </summary>
    public static UserFarm? ParseUserFarm(ReadOnlySpan<byte> data)
    {
        if (data.Length < 96) return null;
        if (!ValidateDiscriminator(data, AccountDiscriminators.UserFarm)) return null;

        int offset = 0;

        var discriminator = ReadBytes(data, 8, ref offset);
        var owner = ReadPubkey(data, ref offset);
        var farm = ReadPubkey(data, ref offset);
        var staked = ReadU64(data, ref offset);
        var rewardDebt = ReadU64(data, ref offset);
        var lockEnd = ReadI64(data, ref offset);

        return new UserFarm
        {
            Discriminator = discriminator,
            Owner = owner,
            Farm = farm,
            Staked = staked,
            RewardDebt = rewardDebt,
            LockEnd = lockEnd
        };
    }

    /// <summary>
    /// Parse a UserFarm account from byte array.
    /// </summary>
    public static UserFarm? ParseUserFarm(byte[] data) => ParseUserFarm(data.AsSpan());

    // ============================================================================
    // Lottery Parsing
    // ============================================================================

    /// <summary>
    /// Parse a Lottery account from raw bytes.
    /// </summary>
    public static Lottery? ParseLottery(ReadOnlySpan<byte> data)
    {
        if (data.Length < 152) return null;
        if (!ValidateDiscriminator(data, AccountDiscriminators.Lottery)) return null;

        int offset = 0;

        var discriminator = ReadBytes(data, 8, ref offset);
        var pool = ReadPubkey(data, ref offset);
        var authority = ReadPubkey(data, ref offset);
        var lotteryVault = ReadPubkey(data, ref offset);
        var ticketPrice = ReadU64(data, ref offset);
        var totalTickets = ReadU64(data, ref offset);
        var prizePool = ReadU64(data, ref offset);
        var endTime = ReadI64(data, ref offset);
        var winningTicket = ReadU64(data, ref offset);
        var drawn = ReadU8(data, ref offset) != 0;
        var claimed = ReadU8(data, ref offset) != 0;
        // _pad[6]

        return new Lottery
        {
            Discriminator = discriminator,
            Pool = pool,
            Authority = authority,
            LotteryVault = lotteryVault,
            TicketPrice = ticketPrice,
            TotalTickets = totalTickets,
            PrizePool = prizePool,
            EndTime = endTime,
            WinningTicket = winningTicket,
            Drawn = drawn,
            Claimed = claimed
        };
    }

    /// <summary>
    /// Parse a Lottery account from byte array.
    /// </summary>
    public static Lottery? ParseLottery(byte[] data) => ParseLottery(data.AsSpan());

    // ============================================================================
    // LotteryEntry Parsing
    // ============================================================================

    /// <summary>
    /// Parse a LotteryEntry account from raw bytes.
    /// </summary>
    public static LotteryEntry? ParseLotteryEntry(ReadOnlySpan<byte> data)
    {
        if (data.Length < 88) return null;
        if (!ValidateDiscriminator(data, AccountDiscriminators.LotEntry)) return null;

        int offset = 0;

        var discriminator = ReadBytes(data, 8, ref offset);
        var owner = ReadPubkey(data, ref offset);
        var lottery = ReadPubkey(data, ref offset);
        var ticketStart = ReadU64(data, ref offset);
        var ticketCount = ReadU64(data, ref offset);

        return new LotteryEntry
        {
            Discriminator = discriminator,
            Owner = owner,
            Lottery = lottery,
            TicketStart = ticketStart,
            TicketCount = ticketCount
        };
    }

    /// <summary>
    /// Parse a LotteryEntry account from byte array.
    /// </summary>
    public static LotteryEntry? ParseLotteryEntry(byte[] data) => ParseLotteryEntry(data.AsSpan());

    // ============================================================================
    // GovProposal Parsing
    // ============================================================================

    /// <summary>
    /// Parse a GovProposal account from raw bytes.
    /// </summary>
    public static GovProposal? ParseGovProposal(ReadOnlySpan<byte> data)
    {
        if (data.Length < 200) return null;
        if (!ValidateDiscriminator(data, AccountDiscriminators.GovProp)) return null;

        int offset = 0;

        var discriminator = ReadBytes(data, 8, ref offset);
        var pool = ReadPubkey(data, ref offset);
        var proposer = ReadPubkey(data, ref offset);
        var propType = (ProposalType)ReadU8(data, ref offset);
        var status = (ProposalStatus)ReadU8(data, ref offset);
        offset += 6; // _pad[6]
        var value = ReadU64(data, ref offset);
        var votesFor = ReadU64(data, ref offset);
        var votesAgainst = ReadU64(data, ref offset);
        var lpSnapshot = ReadU64(data, ref offset);
        var startSlot = ReadI64(data, ref offset);
        var endSlot = ReadI64(data, ref offset);
        var execAfter = ReadI64(data, ref offset);
        var descBytes = ReadBytes(data, 64, ref offset);
        var description = System.Text.Encoding.UTF8.GetString(descBytes).TrimEnd('\0');

        return new GovProposal
        {
            Discriminator = discriminator,
            Pool = pool,
            Proposer = proposer,
            PropType = propType,
            Status = status,
            Value = value,
            VotesFor = votesFor,
            VotesAgainst = votesAgainst,
            LpSnapshot = lpSnapshot,
            StartSlot = startSlot,
            EndSlot = endSlot,
            ExecAfter = execAfter,
            Description = description
        };
    }

    /// <summary>
    /// Parse a GovProposal account from byte array.
    /// </summary>
    public static GovProposal? ParseGovProposal(byte[] data) => ParseGovProposal(data.AsSpan());

    // ============================================================================
    // GovVote Parsing
    // ============================================================================

    /// <summary>
    /// Parse a GovVote account from raw bytes.
    /// </summary>
    public static GovVote? ParseGovVote(ReadOnlySpan<byte> data)
    {
        if (data.Length < 88) return null;
        if (!ValidateDiscriminator(data, AccountDiscriminators.GovVote)) return null;

        int offset = 0;

        var discriminator = ReadBytes(data, 8, ref offset);
        var proposal = ReadPubkey(data, ref offset);
        var voter = ReadPubkey(data, ref offset);
        var amount = ReadU64(data, ref offset);
        var voteFor = ReadU8(data, ref offset) != 0;
        // _pad[7]

        return new GovVote
        {
            Discriminator = discriminator,
            Proposal = proposal,
            Voter = voter,
            Amount = amount,
            VoteFor = voteFor
        };
    }

    /// <summary>
    /// Parse a GovVote account from byte array.
    /// </summary>
    public static GovVote? ParseGovVote(byte[] data) => ParseGovVote(data.AsSpan());

    // ============================================================================
    // Account Type Detection
    // ============================================================================

    /// <summary>
    /// Detect the account type from raw bytes.
    /// </summary>
    public static AccountType? DetectAccountType(ReadOnlySpan<byte> data)
    {
        if (data.Length < 8) return null;

        var disc = data.Slice(0, 8);

        if (disc.SequenceEqual(AccountDiscriminators.Pool)) return AccountType.Pool;
        if (disc.SequenceEqual(AccountDiscriminators.NPool)) return AccountType.NPool;
        if (disc.SequenceEqual(AccountDiscriminators.Farm)) return AccountType.Farm;
        if (disc.SequenceEqual(AccountDiscriminators.UserFarm)) return AccountType.UserFarm;
        if (disc.SequenceEqual(AccountDiscriminators.Lottery)) return AccountType.Lottery;
        if (disc.SequenceEqual(AccountDiscriminators.LotEntry)) return AccountType.LotteryEntry;
        if (disc.SequenceEqual(AccountDiscriminators.Registry)) return AccountType.Registry;
        if (disc.SequenceEqual(AccountDiscriminators.MlBrain)) return AccountType.MlBrain;
        if (disc.SequenceEqual(AccountDiscriminators.GovProp)) return AccountType.GovProposal;
        if (disc.SequenceEqual(AccountDiscriminators.GovVote)) return AccountType.GovVote;

        return null;
    }
}

/// <summary>
/// Account types for the AeX402 program
/// </summary>
public enum AccountType
{
    Pool,
    NPool,
    Farm,
    UserFarm,
    Lottery,
    LotteryEntry,
    Registry,
    MlBrain,
    GovProposal,
    GovVote
}
