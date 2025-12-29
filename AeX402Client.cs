using System.Numerics;
using Solnet.Rpc;
using Solnet.Rpc.Models;
using Solnet.Wallet;

namespace AeX402;

/// <summary>
/// High-level client for interacting with the AeX402 AMM program.
/// Provides convenient methods for common operations.
/// </summary>
public class AeX402Client
{
    private readonly IRpcClient _rpcClient;
    private readonly PublicKey _programId;

    /// <summary>
    /// Create a new AeX402 client.
    /// </summary>
    /// <param name="rpcClient">Solana RPC client</param>
    /// <param name="programId">Optional custom program ID (defaults to production)</param>
    public AeX402Client(IRpcClient rpcClient, PublicKey? programId = null)
    {
        _rpcClient = rpcClient ?? throw new ArgumentNullException(nameof(rpcClient));
        _programId = programId ?? Constants.ProgramId;
    }

    /// <summary>
    /// Create a client connected to the specified endpoint.
    /// </summary>
    public static AeX402Client Create(string rpcUrl, PublicKey? programId = null)
    {
        var rpcClient = ClientFactory.GetClient(rpcUrl);
        return new AeX402Client(rpcClient, programId);
    }

    /// <summary>
    /// Create a client for Solana devnet.
    /// </summary>
    public static AeX402Client Devnet(PublicKey? programId = null)
    {
        return Create("https://api.devnet.solana.com", programId);
    }

    /// <summary>
    /// Create a client for Solana mainnet.
    /// </summary>
    public static AeX402Client Mainnet(PublicKey? programId = null)
    {
        return Create("https://api.mainnet-beta.solana.com", programId);
    }

    // ============================================================================
    // Account Fetching
    // ============================================================================

    /// <summary>
    /// Fetch and parse a 2-token pool.
    /// </summary>
    public async Task<Pool?> GetPoolAsync(PublicKey address)
    {
        var result = await _rpcClient.GetAccountInfoAsync(address.Key);
        if (!result.WasSuccessful || result.Result?.Value?.Data == null)
            return null;

        var data = Convert.FromBase64String(result.Result.Value.Data[0]);
        return AccountParser.ParsePool(data);
    }

    /// <summary>
    /// Fetch and parse an N-token pool.
    /// </summary>
    public async Task<NPool?> GetNPoolAsync(PublicKey address)
    {
        var result = await _rpcClient.GetAccountInfoAsync(address.Key);
        if (!result.WasSuccessful || result.Result?.Value?.Data == null)
            return null;

        var data = Convert.FromBase64String(result.Result.Value.Data[0]);
        return AccountParser.ParseNPool(data);
    }

    /// <summary>
    /// Fetch and parse a farm.
    /// </summary>
    public async Task<Farm?> GetFarmAsync(PublicKey address)
    {
        var result = await _rpcClient.GetAccountInfoAsync(address.Key);
        if (!result.WasSuccessful || result.Result?.Value?.Data == null)
            return null;

        var data = Convert.FromBase64String(result.Result.Value.Data[0]);
        return AccountParser.ParseFarm(data);
    }

    /// <summary>
    /// Fetch and parse a user farm position.
    /// </summary>
    public async Task<UserFarm?> GetUserFarmAsync(PublicKey address)
    {
        var result = await _rpcClient.GetAccountInfoAsync(address.Key);
        if (!result.WasSuccessful || result.Result?.Value?.Data == null)
            return null;

        var data = Convert.FromBase64String(result.Result.Value.Data[0]);
        return AccountParser.ParseUserFarm(data);
    }

    /// <summary>
    /// Fetch and parse a lottery.
    /// </summary>
    public async Task<Lottery?> GetLotteryAsync(PublicKey address)
    {
        var result = await _rpcClient.GetAccountInfoAsync(address.Key);
        if (!result.WasSuccessful || result.Result?.Value?.Data == null)
            return null;

        var data = Convert.FromBase64String(result.Result.Value.Data[0]);
        return AccountParser.ParseLottery(data);
    }

    /// <summary>
    /// Fetch and parse a lottery entry.
    /// </summary>
    public async Task<LotteryEntry?> GetLotteryEntryAsync(PublicKey address)
    {
        var result = await _rpcClient.GetAccountInfoAsync(address.Key);
        if (!result.WasSuccessful || result.Result?.Value?.Data == null)
            return null;

        var data = Convert.FromBase64String(result.Result.Value.Data[0]);
        return AccountParser.ParseLotteryEntry(data);
    }

    // ============================================================================
    // Pool Lookup
    // ============================================================================

    /// <summary>
    /// Find a pool by its token mints.
    /// </summary>
    public async Task<Pool?> FindPoolAsync(PublicKey mint0, PublicKey mint1)
    {
        var (address, _) = PdaDerivation.DerivePoolPda(mint0, mint1, _programId);
        return await GetPoolAsync(address);
    }

    /// <summary>
    /// Get the PDA address for a pool.
    /// </summary>
    public (PublicKey Address, byte Bump) GetPoolAddress(PublicKey mint0, PublicKey mint1)
    {
        return PdaDerivation.DerivePoolPda(mint0, mint1, _programId);
    }

    // ============================================================================
    // Swap Simulation
    // ============================================================================

    /// <summary>
    /// Simulate a swap and return expected output.
    /// </summary>
    public async Task<SwapSimulation?> SimulateSwapAsync(
        PublicKey poolAddress,
        ulong amountIn,
        SwapDirection direction)
    {
        var pool = await GetPoolAsync(poolAddress);
        if (pool == null) return null;

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var currentAmp = StableSwapMath.GetCurrentAmp(
            new BigInteger(pool.Amp),
            new BigInteger(pool.TargetAmp),
            pool.RampStart,
            pool.RampStop,
            now);

        var (balIn, balOut) = direction == SwapDirection.Token0To1
            ? (pool.Balance0, pool.Balance1)
            : (pool.Balance1, pool.Balance0);

        var amountOut = StableSwapMath.SimulateSwap(
            balIn,
            balOut,
            amountIn,
            (ulong)currentAmp,
            pool.FeeBps);

        if (amountOut == null) return null;

        var priceImpact = StableSwapMath.CalcPriceImpact(
            new BigInteger(balIn),
            new BigInteger(balOut),
            new BigInteger(amountIn),
            currentAmp,
            new BigInteger(pool.FeeBps));

        return new SwapSimulation
        {
            AmountIn = amountIn,
            AmountOut = amountOut.Value,
            PriceImpact = priceImpact ?? 0,
            Fee = amountOut.Value * pool.FeeBps / 10000,
            CurrentAmp = (ulong)currentAmp
        };
    }

    /// <summary>
    /// Calculate minimum output with slippage tolerance.
    /// </summary>
    public ulong GetMinOutput(ulong expectedOutput, int slippageBps)
    {
        return expectedOutput * (10000 - (ulong)slippageBps) / 10000;
    }

    // ============================================================================
    // Liquidity Simulation
    // ============================================================================

    /// <summary>
    /// Simulate adding liquidity and return expected LP tokens.
    /// </summary>
    public async Task<ulong?> SimulateAddLiquidityAsync(
        PublicKey poolAddress,
        ulong amount0,
        ulong amount1)
    {
        var pool = await GetPoolAsync(poolAddress);
        if (pool == null) return null;

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var currentAmp = StableSwapMath.GetCurrentAmp(
            new BigInteger(pool.Amp),
            new BigInteger(pool.TargetAmp),
            pool.RampStart,
            pool.RampStop,
            now);

        return StableSwapMath.CalcLpTokens(
            amount0,
            amount1,
            pool.Balance0,
            pool.Balance1,
            pool.LpSupply,
            (ulong)currentAmp);
    }

    /// <summary>
    /// Simulate removing liquidity and return expected token amounts.
    /// </summary>
    public async Task<(ulong Amount0, ulong Amount1)?> SimulateRemoveLiquidityAsync(
        PublicKey poolAddress,
        ulong lpAmount)
    {
        var pool = await GetPoolAsync(poolAddress);
        if (pool == null) return null;

        var result = StableSwapMath.CalcWithdraw(
            new BigInteger(lpAmount),
            new BigInteger(pool.Balance0),
            new BigInteger(pool.Balance1),
            new BigInteger(pool.LpSupply));

        if (result == null) return null;

        return ((ulong)result.Value.Amount0, (ulong)result.Value.Amount1);
    }

    // ============================================================================
    // Pool Statistics
    // ============================================================================

    /// <summary>
    /// Get comprehensive pool statistics.
    /// </summary>
    public async Task<PoolStats?> GetPoolStatsAsync(PublicKey poolAddress)
    {
        var pool = await GetPoolAsync(poolAddress);
        if (pool == null) return null;

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var currentAmp = StableSwapMath.GetCurrentAmp(
            new BigInteger(pool.Amp),
            new BigInteger(pool.TargetAmp),
            pool.RampStart,
            pool.RampStop,
            now);

        var virtualPrice = StableSwapMath.CalcVirtualPrice(
            new BigInteger(pool.Balance0),
            new BigInteger(pool.Balance1),
            new BigInteger(pool.LpSupply),
            currentAmp);

        return new PoolStats
        {
            Balance0 = pool.Balance0,
            Balance1 = pool.Balance1,
            LpSupply = pool.LpSupply,
            TotalVolume = pool.TotalVolume,
            TradeCount = pool.TradeCount,
            FeeBps = pool.FeeBps,
            CurrentAmp = (ulong)currentAmp,
            VirtualPrice = virtualPrice != null ? (decimal)virtualPrice.Value / 1e18m : null,
            Paused = pool.Paused,
            IsRamping = now >= pool.RampStart && now < pool.RampStop
        };
    }

    /// <summary>
    /// Get OHLCV candles from pool analytics.
    /// </summary>
    public async Task<CandleDecoded[]?> GetCandlesAsync(
        PublicKey poolAddress,
        CandleType type)
    {
        var pool = await GetPoolAsync(poolAddress);
        if (pool == null) return null;

        var candles = type == CandleType.Hourly
            ? pool.HourlyCandles
            : pool.DailyCandles;

        return candles.Select(CandleDecoded.FromCandle).ToArray();
    }

    // ============================================================================
    // Farming Calculations
    // ============================================================================

    /// <summary>
    /// Calculate pending farming rewards.
    /// </summary>
    public async Task<ulong?> GetPendingRewardsAsync(
        PublicKey farmAddress,
        PublicKey userPositionAddress)
    {
        var farm = await GetFarmAsync(farmAddress);
        var position = await GetUserFarmAsync(userPositionAddress);

        if (farm == null || position == null) return null;

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var pending = StableSwapMath.CalcPendingRewards(
            new BigInteger(position.Staked),
            new BigInteger(farm.TotalStaked),
            new BigInteger(farm.RewardRate),
            new BigInteger(farm.AccReward),
            new BigInteger(position.RewardDebt),
            farm.LastUpdate,
            now,
            farm.EndTime);

        return (ulong)pending;
    }

    // ============================================================================
    // Utilities
    // ============================================================================

    /// <summary>
    /// Get the current slot.
    /// </summary>
    public async Task<ulong?> GetSlotAsync()
    {
        var result = await _rpcClient.GetSlotAsync();
        return result.WasSuccessful ? result.Result : null;
    }

    /// <summary>
    /// Check if an account exists.
    /// </summary>
    public async Task<bool> AccountExistsAsync(PublicKey address)
    {
        var result = await _rpcClient.GetAccountInfoAsync(address.Key);
        return result.WasSuccessful && result.Result?.Value != null;
    }
}

/// <summary>
/// Swap direction for simulation
/// </summary>
public enum SwapDirection
{
    Token0To1,
    Token1To0
}

/// <summary>
/// Candle type for analytics
/// </summary>
public enum CandleType
{
    Hourly,
    Daily
}

/// <summary>
/// Result of swap simulation
/// </summary>
public record SwapSimulation
{
    public ulong AmountIn { get; init; }
    public ulong AmountOut { get; init; }
    public decimal PriceImpact { get; init; }
    public ulong Fee { get; init; }
    public ulong CurrentAmp { get; init; }
}

/// <summary>
/// Pool statistics
/// </summary>
public record PoolStats
{
    public ulong Balance0 { get; init; }
    public ulong Balance1 { get; init; }
    public ulong LpSupply { get; init; }
    public ulong TotalVolume { get; init; }
    public ulong TradeCount { get; init; }
    public ulong FeeBps { get; init; }
    public ulong CurrentAmp { get; init; }
    public decimal? VirtualPrice { get; init; }
    public bool Paused { get; init; }
    public bool IsRamping { get; init; }

    public decimal FeePercent => FeeBps / 100m;
}
