using System.Numerics;

namespace AeX402;

/// <summary>
/// StableSwap math for off-chain simulation.
/// Uses BigInteger for u128 precision to match on-chain calculations.
/// Implements AeX402 curve: hybrid between constant product (amp=1) and constant sum (amp=infinity).
/// </summary>
public static class StableSwapMath
{
    private static readonly BigInteger One = BigInteger.One;
    private static readonly BigInteger Two = new(2);
    private static readonly BigInteger Three = new(3);
    private static readonly BigInteger Four = new(4);
    private static readonly BigInteger FeeDenominator = new(10000);
    private static readonly BigInteger Precision = new(1_000_000_000_000_000_000); // 1e18

    /// <summary>
    /// Calculate invariant D for 2-token pool using Newton's method.
    /// D represents the total "value" of the pool in a stable-swap context.
    /// </summary>
    /// <param name="x">Balance of token 0</param>
    /// <param name="y">Balance of token 1</param>
    /// <param name="amp">Amplification coefficient</param>
    /// <returns>Invariant D, or null if Newton's method fails to converge</returns>
    public static BigInteger? CalcD(BigInteger x, BigInteger y, BigInteger amp)
    {
        // Guard against division by zero
        if (x.IsZero || y.IsZero) return BigInteger.Zero;

        var s = x + y;
        if (s.IsZero) return BigInteger.Zero;

        var d = s;
        var ann = amp * Four; // A * n^n where n=2

        // Guard against zero amp
        if (ann.IsZero) return null;

        for (int i = 0; i < Constants.NewtonIterations; i++)
        {
            // d_p = d^3 / (4 * x * y)
            var dP = d * d / (x * Two);
            dP = dP * d / (y * Two);

            var dPrev = d;

            // d = (ann * s + d_p * 2) * d / ((ann - 1) * d + 3 * d_p)
            var num = (ann * s + dP * Two) * d;
            var denom = (ann - One) * d + dP * Three;
            if (denom.IsZero) return null;
            d = num / denom;

            // Check convergence (within 1 unit)
            if (BigInteger.Abs(d - dPrev) <= One)
                return d;
        }

        return null; // Failed to converge
    }

    /// <summary>
    /// Calculate output token amount y given new input balance.
    /// Uses Newton's method to solve the invariant equation.
    /// </summary>
    /// <param name="xNew">New balance of input token after swap</param>
    /// <param name="d">Pool invariant D</param>
    /// <param name="amp">Amplification coefficient</param>
    /// <returns>New balance of output token, or null if fails to converge</returns>
    public static BigInteger? CalcY(BigInteger xNew, BigInteger d, BigInteger amp)
    {
        // Guard against division by zero
        if (xNew.IsZero) return null;

        var ann = amp * Four;

        // Guard against zero amp
        if (ann.IsZero) return null;

        // c = d^3 / (4 * x_new * ann)
        var c = d * d / (xNew * Two);
        c = c * d / (ann * Two);

        // b = x_new + d / ann
        var b = xNew + d / ann;

        var y = d;

        for (int i = 0; i < Constants.NewtonIterations; i++)
        {
            var yPrev = y;

            // y = (y^2 + c) / (2y + b - d)
            var num = y * y + c;
            var denom = y * Two + b - d;
            if (denom.IsZero) return null;
            y = num / denom;

            // Check convergence
            if (BigInteger.Abs(y - yPrev) <= One)
                return y;
        }

        return null;
    }

    /// <summary>
    /// Calculate invariant D for N-token pool.
    /// </summary>
    /// <param name="balances">Token balances</param>
    /// <param name="amp">Amplification coefficient</param>
    /// <returns>Invariant D, or null if fails to converge</returns>
    public static BigInteger? CalcDN(BigInteger[] balances, BigInteger amp)
    {
        int n = balances.Length;
        if (n < 2 || n > Constants.MaxTokens) return null;

        var s = BigInteger.Zero;
        foreach (var bal in balances)
            s += bal;

        if (s.IsZero) return BigInteger.Zero;

        var d = s;
        var ann = amp * BigInteger.Pow(new BigInteger(n), n); // A * n^n

        for (int i = 0; i < Constants.NewtonIterations; i++)
        {
            // d_p = d^(n+1) / (n^n * prod(balances))
            var dP = d;
            foreach (var bal in balances)
            {
                dP = dP * d / (bal * n);
            }

            var dPrev = d;

            // d = (ann * s + d_p * n) * d / ((ann - 1) * d + (n + 1) * d_p)
            var num = (ann * s + dP * n) * d;
            var denom = (ann - One) * d + dP * (n + 1);
            d = num / denom;

            if (BigInteger.Abs(d - dPrev) <= One)
                return d;
        }

        return null;
    }

    /// <summary>
    /// Calculate output amount for N-token pool swap.
    /// </summary>
    /// <param name="balances">Current balances</param>
    /// <param name="fromIdx">Input token index</param>
    /// <param name="toIdx">Output token index</param>
    /// <param name="d">Pool invariant</param>
    /// <param name="amp">Amplification coefficient</param>
    /// <returns>New balance of output token, or null if fails</returns>
    public static BigInteger? CalcYN(BigInteger[] balances, int fromIdx, int toIdx, BigInteger d, BigInteger amp)
    {
        int n = balances.Length;
        var ann = amp * BigInteger.Pow(new BigInteger(n), n);

        // Calculate c and sum excluding output token
        var c = d;
        var s = BigInteger.Zero;

        for (int i = 0; i < n; i++)
        {
            if (i == toIdx) continue;
            var xi = balances[i];
            s += xi;
            c = c * d / (xi * n);
        }
        c = c * d / (ann * n);

        // b = s + d / ann
        var b = s + d / ann;

        var y = d;

        for (int i = 0; i < Constants.NewtonIterations; i++)
        {
            var yPrev = y;

            // y = (y^2 + c) / (2y + b - d)
            var num = y * y + c;
            var denom = y * Two + b - d;
            y = num / denom;

            if (BigInteger.Abs(y - yPrev) <= One)
                return y;
        }

        return null;
    }

    /// <summary>
    /// Simulate a swap and return output amount.
    /// </summary>
    /// <param name="balIn">Current balance of input token</param>
    /// <param name="balOut">Current balance of output token</param>
    /// <param name="amountIn">Amount of input token</param>
    /// <param name="amp">Amplification coefficient</param>
    /// <param name="feeBps">Fee in basis points</param>
    /// <returns>Amount of output token (after fee), or null if calculation fails</returns>
    public static BigInteger? SimulateSwap(
        BigInteger balIn,
        BigInteger balOut,
        BigInteger amountIn,
        BigInteger amp,
        BigInteger feeBps)
    {
        var d = CalcD(balIn, balOut, amp);
        if (d == null) return null;

        var newBalIn = balIn + amountIn;
        var newBalOut = CalcY(newBalIn, d.Value, amp);
        if (newBalOut == null) return null;

        var amountOut = balOut - newBalOut.Value;
        if (amountOut <= BigInteger.Zero) return null;

        // Apply fee
        var fee = amountOut * feeBps / FeeDenominator;
        amountOut -= fee;

        return amountOut;
    }

    /// <summary>
    /// Simulate swap with ulong values (convenience method).
    /// </summary>
    public static ulong? SimulateSwap(
        ulong balIn,
        ulong balOut,
        ulong amountIn,
        ulong amp,
        ulong feeBps)
    {
        var result = SimulateSwap(
            new BigInteger(balIn),
            new BigInteger(balOut),
            new BigInteger(amountIn),
            new BigInteger(amp),
            new BigInteger(feeBps));

        if (result == null || result > ulong.MaxValue)
            return null;

        return (ulong)result.Value;
    }

    /// <summary>
    /// Calculate LP tokens to mint for a deposit.
    /// </summary>
    /// <param name="amt0">Deposit amount token 0</param>
    /// <param name="amt1">Deposit amount token 1</param>
    /// <param name="bal0">Current balance token 0</param>
    /// <param name="bal1">Current balance token 1</param>
    /// <param name="lpSupply">Current LP token supply</param>
    /// <param name="amp">Amplification coefficient</param>
    /// <returns>LP tokens to mint, or null if calculation fails</returns>
    public static BigInteger? CalcLpTokens(
        BigInteger amt0,
        BigInteger amt1,
        BigInteger bal0,
        BigInteger bal1,
        BigInteger lpSupply,
        BigInteger amp)
    {
        if (lpSupply.IsZero)
        {
            // Initial deposit: LP = sqrt(amt0 * amt1)
            return Sqrt(amt0 * amt1);
        }

        var d0 = CalcD(bal0, bal1, amp);
        var d1 = CalcD(bal0 + amt0, bal1 + amt1, amp);

        if (d0 == null || d1 == null || d0.Value.IsZero)
            return null;

        // LP tokens = lp_supply * (d1 - d0) / d0
        return lpSupply * (d1.Value - d0.Value) / d0.Value;
    }

    /// <summary>
    /// Calculate LP tokens for deposit (convenience method).
    /// </summary>
    public static ulong? CalcLpTokens(
        ulong amt0,
        ulong amt1,
        ulong bal0,
        ulong bal1,
        ulong lpSupply,
        ulong amp)
    {
        var result = CalcLpTokens(
            new BigInteger(amt0),
            new BigInteger(amt1),
            new BigInteger(bal0),
            new BigInteger(bal1),
            new BigInteger(lpSupply),
            new BigInteger(amp));

        if (result == null || result > ulong.MaxValue)
            return null;

        return (ulong)result.Value;
    }

    /// <summary>
    /// Calculate tokens to receive for LP burn.
    /// </summary>
    /// <param name="lpAmount">LP tokens to burn</param>
    /// <param name="bal0">Current balance token 0</param>
    /// <param name="bal1">Current balance token 1</param>
    /// <param name="lpSupply">Total LP supply</param>
    /// <returns>Tuple of (amount0, amount1) or null</returns>
    public static (BigInteger Amount0, BigInteger Amount1)? CalcWithdraw(
        BigInteger lpAmount,
        BigInteger bal0,
        BigInteger bal1,
        BigInteger lpSupply)
    {
        if (lpSupply.IsZero) return null;

        var amount0 = bal0 * lpAmount / lpSupply;
        var amount1 = bal1 * lpAmount / lpSupply;

        return (amount0, amount1);
    }

    /// <summary>
    /// Calculate current amp during ramping period.
    /// </summary>
    /// <param name="amp">Initial amplification</param>
    /// <param name="targetAmp">Target amplification</param>
    /// <param name="rampStart">Ramp start timestamp</param>
    /// <param name="rampEnd">Ramp end timestamp</param>
    /// <param name="now">Current timestamp</param>
    /// <returns>Current amplification value</returns>
    public static BigInteger GetCurrentAmp(
        BigInteger amp,
        BigInteger targetAmp,
        long rampStart,
        long rampEnd,
        long now)
    {
        if (now >= rampEnd || rampEnd == rampStart)
            return targetAmp;

        if (now <= rampStart)
            return amp;

        var elapsed = new BigInteger(now - rampStart);
        var duration = new BigInteger(rampEnd - rampStart);

        if (targetAmp > amp)
        {
            var diff = targetAmp - amp;
            return amp + diff * elapsed / duration;
        }
        else
        {
            var diff = amp - targetAmp;
            return amp - diff * elapsed / duration;
        }
    }

    /// <summary>
    /// Calculate price impact for a swap.
    /// </summary>
    /// <param name="balIn">Balance of input token</param>
    /// <param name="balOut">Balance of output token</param>
    /// <param name="amountIn">Amount of input token</param>
    /// <param name="amp">Amplification coefficient</param>
    /// <param name="feeBps">Fee in basis points</param>
    /// <returns>Price impact as decimal (0.01 = 1%), or null if calculation fails</returns>
    public static decimal? CalcPriceImpact(
        BigInteger balIn,
        BigInteger balOut,
        BigInteger amountIn,
        BigInteger amp,
        BigInteger feeBps)
    {
        var amountOut = SimulateSwap(balIn, balOut, amountIn, amp, feeBps);
        if (amountOut == null || amountIn.IsZero) return null;

        // Ideal price (no slippage) = amountIn / 1 (for equal value tokens)
        // Actual ratio = amountOut / amountIn
        // Price impact = 1 - (amountOut / amountIn)

        var ratio = (decimal)amountOut.Value * 1_000_000_000m / (decimal)amountIn;
        return 1m - (ratio / 1_000_000_000m);
    }

    /// <summary>
    /// Calculate minimum output with slippage tolerance.
    /// </summary>
    /// <param name="expectedOutput">Expected output amount</param>
    /// <param name="slippageBps">Slippage tolerance in basis points (100 = 1%)</param>
    /// <returns>Minimum acceptable output</returns>
    public static BigInteger CalcMinOutput(BigInteger expectedOutput, int slippageBps)
    {
        var slippage = new BigInteger(slippageBps);
        return expectedOutput * (FeeDenominator - slippage) / FeeDenominator;
    }

    /// <summary>
    /// Calculate virtual price (LP value relative to underlying).
    /// Virtual price should only increase over time from fees.
    /// </summary>
    /// <param name="bal0">Balance token 0</param>
    /// <param name="bal1">Balance token 1</param>
    /// <param name="lpSupply">Total LP supply</param>
    /// <param name="amp">Amplification coefficient</param>
    /// <returns>Virtual price (scaled 1e18), or null if calculation fails</returns>
    public static BigInteger? CalcVirtualPrice(
        BigInteger bal0,
        BigInteger bal1,
        BigInteger lpSupply,
        BigInteger amp)
    {
        if (lpSupply.IsZero) return null;

        var d = CalcD(bal0, bal1, amp);
        if (d == null) return null;

        // Virtual price = D * 1e18 / lpSupply
        return d.Value * Precision / lpSupply;
    }

    /// <summary>
    /// Check if swap would cause excessive pool imbalance.
    /// </summary>
    /// <param name="bal0">Balance token 0</param>
    /// <param name="bal1">Balance token 1</param>
    /// <param name="maxImbalanceRatio">Maximum allowed imbalance (default 10x)</param>
    /// <returns>True if pool is balanced within limits</returns>
    public static bool CheckImbalance(
        BigInteger bal0,
        BigInteger bal1,
        int maxImbalanceRatio = 10)
    {
        if (bal0.IsZero || bal1.IsZero) return false;

        var ratio = bal0 > bal1
            ? (decimal)bal0 / (decimal)bal1
            : (decimal)bal1 / (decimal)bal0;

        return ratio <= maxImbalanceRatio;
    }

    /// <summary>
    /// Calculate spot price (token1 per token0).
    /// </summary>
    /// <param name="bal0">Balance token 0</param>
    /// <param name="bal1">Balance token 1</param>
    /// <param name="amp">Amplification coefficient</param>
    /// <returns>Spot price as decimal, or null if calculation fails</returns>
    public static decimal? CalcSpotPrice(BigInteger bal0, BigInteger bal1, BigInteger amp)
    {
        if (bal0.IsZero || bal1.IsZero) return null;

        // For a small swap, calculate the marginal exchange rate
        var smallAmount = BigInteger.Max(bal0 / 10000, One);
        var output = SimulateSwap(bal0, bal1, smallAmount, amp, BigInteger.Zero);

        if (output == null || output.Value.IsZero) return null;

        return (decimal)output.Value / (decimal)smallAmount;
    }

    /// <summary>
    /// Integer square root using Newton's method.
    /// </summary>
    private static BigInteger Sqrt(BigInteger n)
    {
        if (n.IsZero) return BigInteger.Zero;
        if (n <= Three) return One;

        var x = n;
        var y = (x + One) / Two;

        while (y < x)
        {
            x = y;
            y = (x + n / x) / Two;
        }

        return x;
    }

    /// <summary>
    /// Calculate fee for a flash loan based on size and volatility.
    /// </summary>
    /// <param name="amount">Loan amount</param>
    /// <param name="poolBalance">Pool balance of the borrowed token</param>
    /// <param name="isVolatile">Whether pool has high recent volatility</param>
    /// <returns>Fee amount in basis points</returns>
    public static int CalcFlashLoanFee(BigInteger amount, BigInteger poolBalance, bool isVolatile)
    {
        const int BaseFee = 9; // 0.09%
        const int MaxFee = 100; // 1%

        if (poolBalance.IsZero) return MaxFee;

        // Size multiplier: +1 bps per 1% of pool borrowed
        var sizePct = (int)((amount * 100) / poolBalance);
        var sizeFee = Math.Min(sizePct, 50);

        // Volatility multiplier: +10 bps if volatile
        var volFee = isVolatile ? 10 : 0;

        return Math.Min(BaseFee + sizeFee + volFee, MaxFee);
    }

    /// <summary>
    /// Calculate expected rewards for a farming position.
    /// </summary>
    /// <param name="staked">User's staked LP tokens</param>
    /// <param name="totalStaked">Total staked in farm</param>
    /// <param name="rewardRate">Rewards per second</param>
    /// <param name="accReward">Accumulated reward per share (scaled 1e12)</param>
    /// <param name="rewardDebt">User's reward debt</param>
    /// <param name="lastUpdate">Last update timestamp</param>
    /// <param name="now">Current timestamp</param>
    /// <param name="endTime">Farm end timestamp</param>
    /// <returns>Pending rewards</returns>
    public static BigInteger CalcPendingRewards(
        BigInteger staked,
        BigInteger totalStaked,
        BigInteger rewardRate,
        BigInteger accReward,
        BigInteger rewardDebt,
        long lastUpdate,
        long now,
        long endTime)
    {
        if (totalStaked.IsZero) return BigInteger.Zero;

        var effectiveNow = Math.Min(now, endTime);
        var elapsed = effectiveNow - lastUpdate;
        if (elapsed <= 0) elapsed = 0;

        var newRewards = new BigInteger(elapsed) * rewardRate;
        var scaleFactor = new BigInteger(1_000_000_000_000); // 1e12
        var newAccReward = accReward + (newRewards * scaleFactor / totalStaked);

        var totalEarned = staked * newAccReward / scaleFactor;
        return totalEarned - rewardDebt;
    }
}
