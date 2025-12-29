using Solnet.Programs;
using Solnet.Rpc.Models;
using Solnet.Wallet;

namespace AeX402;

/// <summary>
/// Builder for AeX402 instructions.
/// All methods return TransactionInstruction that can be added to transactions.
/// </summary>
public static class InstructionBuilder
{
    // ============================================================================
    // Helper Methods
    // ============================================================================

    private static void WriteU8(Span<byte> data, byte value, ref int offset)
    {
        data[offset] = value;
        offset += 1;
    }

    private static void WriteU64(Span<byte> data, ulong value, ref int offset)
    {
        BitConverter.TryWriteBytes(data.Slice(offset, 8), value);
        offset += 8;
    }

    private static void WriteI64(Span<byte> data, long value, ref int offset)
    {
        BitConverter.TryWriteBytes(data.Slice(offset, 8), value);
        offset += 8;
    }

    private static AccountMeta ReadOnly(PublicKey key) =>
        AccountMeta.ReadOnly(key, false);

    private static AccountMeta Writable(PublicKey key) =>
        AccountMeta.Writable(key, false);

    private static AccountMeta Signer(PublicKey key) =>
        AccountMeta.ReadOnly(key, true);

    private static AccountMeta WritableSigner(PublicKey key) =>
        AccountMeta.Writable(key, true);

    // ============================================================================
    // Pool Creation Instructions
    // ============================================================================

    /// <summary>
    /// Create a new 2-token pool.
    /// Accounts: [pool(w), mint0, mint1, authority(s+w), system_program]
    /// </summary>
    public static TransactionInstruction CreatePool(
        PublicKey pool,
        PublicKey mint0,
        PublicKey mint1,
        PublicKey authority,
        ulong amp,
        byte bump)
    {
        var data = new byte[17];
        Discriminators.CreatePool.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amp, ref offset);
        WriteU8(data.AsSpan(), bump, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                ReadOnly(mint0),
                ReadOnly(mint1),
                WritableSigner(authority),
                ReadOnly(SystemProgram.ProgramIdKey)
            },
            Data = data
        };
    }

    /// <summary>
    /// Create an N-token pool (2-8 tokens).
    /// Accounts: [pool(w), mint0, mint1, ..., mintN, authority(s+w), system_program]
    /// </summary>
    public static TransactionInstruction CreateNPool(
        PublicKey pool,
        PublicKey[] mints,
        PublicKey authority,
        ulong amp,
        byte nTokens,
        byte bump)
    {
        if (mints.Length < 2 || mints.Length > Constants.MaxTokens)
            throw new ArgumentException("N-Pool requires 2-8 token mints");

        var data = new byte[18];
        Discriminators.CreatePn.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amp, ref offset);
        WriteU8(data.AsSpan(), nTokens, ref offset);
        WriteU8(data.AsSpan(), bump, ref offset);

        var keys = new List<AccountMeta> { Writable(pool) };
        foreach (var mint in mints)
        {
            keys.Add(ReadOnly(mint));
        }
        keys.Add(WritableSigner(authority));
        keys.Add(ReadOnly(SystemProgram.ProgramIdKey));

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = keys,
            Data = data
        };
    }

    /// <summary>
    /// Initialize token 0 vault.
    /// Accounts: [pool(w), vault, authority(s), system_program]
    /// </summary>
    public static TransactionInstruction InitT0Vault(
        PublicKey pool,
        PublicKey vault,
        PublicKey authority)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                ReadOnly(vault),
                Signer(authority),
                ReadOnly(SystemProgram.ProgramIdKey)
            },
            Data = Discriminators.InitT0V
        };
    }

    /// <summary>
    /// Initialize token 1 vault.
    /// Accounts: [pool(w), vault, authority(s), system_program]
    /// </summary>
    public static TransactionInstruction InitT1Vault(
        PublicKey pool,
        PublicKey vault,
        PublicKey authority)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                ReadOnly(vault),
                Signer(authority),
                ReadOnly(SystemProgram.ProgramIdKey)
            },
            Data = Discriminators.InitT1V
        };
    }

    /// <summary>
    /// Initialize LP mint.
    /// Accounts: [pool(w), lp_mint, authority(s), system_program]
    /// </summary>
    public static TransactionInstruction InitLpMint(
        PublicKey pool,
        PublicKey lpMint,
        PublicKey authority)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                ReadOnly(lpMint),
                Signer(authority),
                ReadOnly(SystemProgram.ProgramIdKey)
            },
            Data = Discriminators.InitLpMint
        };
    }

    // ============================================================================
    // Swap Instructions
    // ============================================================================

    /// <summary>
    /// Generic swap with from/to indices.
    /// Accounts: [pool(w), vault0(w), vault1(w), user_t0(w), user_t1(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction Swap(
        PublicKey pool,
        PublicKey vault0,
        PublicKey vault1,
        PublicKey userToken0,
        PublicKey userToken1,
        PublicKey user,
        byte from,
        byte to,
        ulong amountIn,
        ulong minOut,
        long deadline,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[34];
        Discriminators.Swap.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU8(data.AsSpan(), from, ref offset);
        WriteU8(data.AsSpan(), to, ref offset);
        WriteU64(data.AsSpan(), amountIn, ref offset);
        WriteU64(data.AsSpan(), minOut, ref offset);
        WriteI64(data.AsSpan(), deadline, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vault0),
                Writable(vault1),
                Writable(userToken0),
                Writable(userToken1),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    /// <summary>
    /// Swap token 0 to token 1.
    /// Accounts: [pool(w), vault0(w), vault1(w), user_t0(w), user_t1(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction SwapT0T1(
        PublicKey pool,
        PublicKey vault0,
        PublicKey vault1,
        PublicKey userToken0,
        PublicKey userToken1,
        PublicKey user,
        ulong amountIn,
        ulong minOut,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[24];
        Discriminators.SwapT0T1.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amountIn, ref offset);
        WriteU64(data.AsSpan(), minOut, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vault0),
                Writable(vault1),
                Writable(userToken0),
                Writable(userToken1),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    /// <summary>
    /// Swap token 1 to token 0.
    /// Accounts: [pool(w), vault0(w), vault1(w), user_t0(w), user_t1(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction SwapT1T0(
        PublicKey pool,
        PublicKey vault0,
        PublicKey vault1,
        PublicKey userToken0,
        PublicKey userToken1,
        PublicKey user,
        ulong amountIn,
        ulong minOut,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[24];
        Discriminators.SwapT1T0.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amountIn, ref offset);
        WriteU64(data.AsSpan(), minOut, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vault0),
                Writable(vault1),
                Writable(userToken0),
                Writable(userToken1),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    /// <summary>
    /// N-pool swap.
    /// Accounts: [pool(w), vault_in(w), vault_out(w), user_in(w), user_out(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction SwapN(
        PublicKey pool,
        PublicKey vaultIn,
        PublicKey vaultOut,
        PublicKey userTokenIn,
        PublicKey userTokenOut,
        PublicKey user,
        byte fromIdx,
        byte toIdx,
        ulong amountIn,
        ulong minOut,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[26];
        Discriminators.SwapN.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU8(data.AsSpan(), fromIdx, ref offset);
        WriteU8(data.AsSpan(), toIdx, ref offset);
        WriteU64(data.AsSpan(), amountIn, ref offset);
        WriteU64(data.AsSpan(), minOut, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vaultIn),
                Writable(vaultOut),
                Writable(userTokenIn),
                Writable(userTokenOut),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    // ============================================================================
    // Liquidity Instructions
    // ============================================================================

    /// <summary>
    /// Add liquidity to 2-token pool.
    /// Accounts: [pool(w), vault0(w), vault1(w), lp_mint(w), user_t0(w), user_t1(w), user_lp(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction AddLiquidity(
        PublicKey pool,
        PublicKey vault0,
        PublicKey vault1,
        PublicKey lpMint,
        PublicKey userToken0,
        PublicKey userToken1,
        PublicKey userLp,
        PublicKey user,
        ulong amount0,
        ulong amount1,
        ulong minLp,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[32];
        Discriminators.AddLiq.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amount0, ref offset);
        WriteU64(data.AsSpan(), amount1, ref offset);
        WriteU64(data.AsSpan(), minLp, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vault0),
                Writable(vault1),
                Writable(lpMint),
                Writable(userToken0),
                Writable(userToken1),
                Writable(userLp),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    /// <summary>
    /// Single-sided add liquidity.
    /// Accounts: [pool(w), vault_in(w), lp_mint(w), user_in(w), user_lp(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction AddLiquidity1(
        PublicKey pool,
        PublicKey vaultIn,
        PublicKey lpMint,
        PublicKey userTokenIn,
        PublicKey userLp,
        PublicKey user,
        ulong amountIn,
        ulong minLp,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[24];
        Discriminators.AddLiq1.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amountIn, ref offset);
        WriteU64(data.AsSpan(), minLp, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vaultIn),
                Writable(lpMint),
                Writable(userTokenIn),
                Writable(userLp),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    /// <summary>
    /// Remove liquidity from 2-token pool.
    /// Accounts: [pool(w), vault0(w), vault1(w), lp_mint(w), user_t0(w), user_t1(w), user_lp(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction RemoveLiquidity(
        PublicKey pool,
        PublicKey vault0,
        PublicKey vault1,
        PublicKey lpMint,
        PublicKey userToken0,
        PublicKey userToken1,
        PublicKey userLp,
        PublicKey user,
        ulong lpAmount,
        ulong min0,
        ulong min1,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[32];
        Discriminators.RemLiq.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), lpAmount, ref offset);
        WriteU64(data.AsSpan(), min0, ref offset);
        WriteU64(data.AsSpan(), min1, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vault0),
                Writable(vault1),
                Writable(lpMint),
                Writable(userToken0),
                Writable(userToken1),
                Writable(userLp),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    // ============================================================================
    // Admin Instructions
    // ============================================================================

    /// <summary>
    /// Pause or unpause the pool.
    /// Accounts: [pool(w), authority(s)]
    /// </summary>
    public static TransactionInstruction SetPause(
        PublicKey pool,
        PublicKey authority,
        bool paused)
    {
        var data = new byte[9];
        Discriminators.SetPause.CopyTo(data.AsSpan());
        data[8] = (byte)(paused ? 1 : 0);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(authority)
            },
            Data = data
        };
    }

    /// <summary>
    /// Update swap fee.
    /// Accounts: [pool(w), authority(s)]
    /// </summary>
    public static TransactionInstruction UpdateFee(
        PublicKey pool,
        PublicKey authority,
        ulong feeBps)
    {
        var data = new byte[16];
        Discriminators.UpdateFee.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), feeBps, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(authority)
            },
            Data = data
        };
    }

    /// <summary>
    /// Withdraw accumulated admin fees.
    /// Accounts: [pool(w), vault0(w), vault1(w), dest0(w), dest1(w), authority(s), token_program]
    /// </summary>
    public static TransactionInstruction WithdrawFee(
        PublicKey pool,
        PublicKey vault0,
        PublicKey vault1,
        PublicKey dest0,
        PublicKey dest1,
        PublicKey authority,
        PublicKey? tokenProgram = null)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vault0),
                Writable(vault1),
                Writable(dest0),
                Writable(dest1),
                Signer(authority),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = Discriminators.WithdrawFee
        };
    }

    /// <summary>
    /// Commit amp change (start timelock).
    /// Accounts: [pool(w), authority(s)]
    /// </summary>
    public static TransactionInstruction CommitAmp(
        PublicKey pool,
        PublicKey authority,
        ulong targetAmp)
    {
        var data = new byte[16];
        Discriminators.CommitAmp.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), targetAmp, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(authority)
            },
            Data = data
        };
    }

    /// <summary>
    /// Start amp ramping (after commit delay).
    /// Accounts: [pool(w), authority(s)]
    /// </summary>
    public static TransactionInstruction RampAmp(
        PublicKey pool,
        PublicKey authority,
        ulong targetAmp,
        long duration)
    {
        var data = new byte[24];
        Discriminators.RampAmp.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), targetAmp, ref offset);
        WriteI64(data.AsSpan(), duration, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(authority)
            },
            Data = data
        };
    }

    /// <summary>
    /// Stop amp ramping.
    /// Accounts: [pool(w), authority(s)]
    /// </summary>
    public static TransactionInstruction StopRamp(
        PublicKey pool,
        PublicKey authority)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(authority)
            },
            Data = Discriminators.StopRamp
        };
    }

    /// <summary>
    /// Initiate authority transfer.
    /// Accounts: [pool(w), authority(s), new_authority]
    /// </summary>
    public static TransactionInstruction InitAuthTransfer(
        PublicKey pool,
        PublicKey authority,
        PublicKey newAuthority)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(authority),
                ReadOnly(newAuthority)
            },
            Data = Discriminators.InitAuth
        };
    }

    /// <summary>
    /// Complete authority transfer.
    /// Accounts: [pool(w), new_authority(s)]
    /// </summary>
    public static TransactionInstruction CompleteAuthTransfer(
        PublicKey pool,
        PublicKey newAuthority)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(newAuthority)
            },
            Data = Discriminators.ComplAuth
        };
    }

    /// <summary>
    /// Cancel authority transfer.
    /// Accounts: [pool(w), authority(s)]
    /// </summary>
    public static TransactionInstruction CancelAuthTransfer(
        PublicKey pool,
        PublicKey authority)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(authority)
            },
            Data = Discriminators.CancelAuth
        };
    }

    // ============================================================================
    // Farming Instructions
    // ============================================================================

    /// <summary>
    /// Create a farming period.
    /// Accounts: [farm(w), pool, reward_mint, authority(s+w), system_program]
    /// </summary>
    public static TransactionInstruction CreateFarm(
        PublicKey farm,
        PublicKey pool,
        PublicKey rewardMint,
        PublicKey authority,
        ulong rewardRate,
        long startTime,
        long endTime)
    {
        var data = new byte[32];
        Discriminators.CreateFarm.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), rewardRate, ref offset);
        WriteI64(data.AsSpan(), startTime, ref offset);
        WriteI64(data.AsSpan(), endTime, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(farm),
                ReadOnly(pool),
                ReadOnly(rewardMint),
                WritableSigner(authority),
                ReadOnly(SystemProgram.ProgramIdKey)
            },
            Data = data
        };
    }

    /// <summary>
    /// Stake LP tokens.
    /// Accounts: [user_position(w), farm(w), user_lp(w), lp_vault(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction StakeLp(
        PublicKey userPosition,
        PublicKey farm,
        PublicKey userLp,
        PublicKey lpVault,
        PublicKey user,
        ulong amount,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[16];
        Discriminators.StakeLp.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amount, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(userPosition),
                Writable(farm),
                Writable(userLp),
                Writable(lpVault),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    /// <summary>
    /// Unstake LP tokens.
    /// Accounts: [user_position(w), farm(w), user_lp(w), lp_vault(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction UnstakeLp(
        PublicKey userPosition,
        PublicKey farm,
        PublicKey userLp,
        PublicKey lpVault,
        PublicKey user,
        ulong amount,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[16];
        Discriminators.UnstakeLp.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amount, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(userPosition),
                Writable(farm),
                Writable(userLp),
                Writable(lpVault),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    /// <summary>
    /// Claim farming rewards.
    /// Accounts: [user_position(w), farm(w), pool, reward_vault(w), user_reward(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction ClaimFarm(
        PublicKey userPosition,
        PublicKey farm,
        PublicKey pool,
        PublicKey rewardVault,
        PublicKey userReward,
        PublicKey user,
        PublicKey? tokenProgram = null)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(userPosition),
                Writable(farm),
                ReadOnly(pool),
                Writable(rewardVault),
                Writable(userReward),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = Discriminators.ClaimFarm
        };
    }

    /// <summary>
    /// Lock LP tokens for boosted rewards.
    /// Accounts: [user_position(w), farm, user(s), system_program]
    /// </summary>
    public static TransactionInstruction LockLp(
        PublicKey userPosition,
        PublicKey farm,
        PublicKey user,
        ulong amount,
        long duration)
    {
        var data = new byte[24];
        Discriminators.LockLp.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amount, ref offset);
        WriteI64(data.AsSpan(), duration, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(userPosition),
                ReadOnly(farm),
                Signer(user),
                ReadOnly(SystemProgram.ProgramIdKey)
            },
            Data = data
        };
    }

    /// <summary>
    /// Claim unlocked LP tokens.
    /// Accounts: [user_position(w), farm, user(s), system_program]
    /// </summary>
    public static TransactionInstruction ClaimUnlockedLp(
        PublicKey userPosition,
        PublicKey farm,
        PublicKey user)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(userPosition),
                ReadOnly(farm),
                Signer(user),
                ReadOnly(SystemProgram.ProgramIdKey)
            },
            Data = Discriminators.ClaimUnlp
        };
    }

    // ============================================================================
    // Lottery Instructions
    // ============================================================================

    /// <summary>
    /// Create a lottery for a pool.
    /// Accounts: [lottery(w), pool, lottery_vault, authority(s), system_program]
    /// </summary>
    public static TransactionInstruction CreateLottery(
        PublicKey lottery,
        PublicKey pool,
        PublicKey lotteryVault,
        PublicKey authority,
        ulong ticketPrice,
        long endTime)
    {
        var data = new byte[24];
        Discriminators.CreateLot.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), ticketPrice, ref offset);
        WriteI64(data.AsSpan(), endTime, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(lottery),
                ReadOnly(pool),
                ReadOnly(lotteryVault),
                Signer(authority),
                ReadOnly(SystemProgram.ProgramIdKey)
            },
            Data = data
        };
    }

    /// <summary>
    /// Enter the lottery.
    /// Accounts: [lottery(w), user_entry(w), user(s), user_lp(w), lottery_vault(w), token_program]
    /// </summary>
    public static TransactionInstruction EnterLottery(
        PublicKey lottery,
        PublicKey userEntry,
        PublicKey user,
        PublicKey userLp,
        PublicKey lotteryVault,
        ulong ticketCount,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[16];
        Discriminators.EnterLot.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), ticketCount, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(lottery),
                Writable(userEntry),
                Signer(user),
                Writable(userLp),
                Writable(lotteryVault),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    /// <summary>
    /// Draw the lottery winner.
    /// Accounts: [lottery(w), authority(s), recent_slothashes]
    /// </summary>
    public static TransactionInstruction DrawLottery(
        PublicKey lottery,
        PublicKey authority,
        PublicKey recentSlothashes,
        ulong randomSeed)
    {
        var data = new byte[16];
        Discriminators.DrawLot.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), randomSeed, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(lottery),
                Signer(authority),
                ReadOnly(recentSlothashes)
            },
            Data = data
        };
    }

    /// <summary>
    /// Claim lottery prize.
    /// Accounts: [lottery(w), user_entry, user(s), user_lp(w), lottery_vault(w), pool, token_program]
    /// </summary>
    public static TransactionInstruction ClaimLottery(
        PublicKey lottery,
        PublicKey userEntry,
        PublicKey user,
        PublicKey userLp,
        PublicKey lotteryVault,
        PublicKey pool,
        PublicKey? tokenProgram = null)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(lottery),
                ReadOnly(userEntry),
                Signer(user),
                Writable(userLp),
                Writable(lotteryVault),
                ReadOnly(pool),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = Discriminators.ClaimLot
        };
    }

    // ============================================================================
    // TWAP Oracle Instruction
    // ============================================================================

    /// <summary>
    /// Get TWAP price from oracle.
    /// Accounts: [pool]
    /// </summary>
    public static TransactionInstruction GetTwap(
        PublicKey pool,
        TwapWindow window)
    {
        var data = new byte[9];
        Discriminators.GetTwap.CopyTo(data.AsSpan());
        data[8] = (byte)window;

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                ReadOnly(pool)
            },
            Data = data
        };
    }

    // ============================================================================
    // Governance Instructions
    // ============================================================================

    /// <summary>
    /// Create a governance proposal.
    /// Accounts: [proposal(w), pool, lp_mint, proposer_lp, proposer(s), system_program]
    /// </summary>
    public static TransactionInstruction CreateProposal(
        PublicKey proposal,
        PublicKey pool,
        PublicKey lpMint,
        PublicKey proposerLp,
        PublicKey proposer,
        ProposalType propType,
        ulong value,
        string description)
    {
        var descBytes = System.Text.Encoding.UTF8.GetBytes(description);
        var descPadded = new byte[64];
        Array.Copy(descBytes, descPadded, Math.Min(descBytes.Length, 64));

        var data = new byte[81]; // 8 + 1 + 8 + 64
        Discriminators.GovProp.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU8(data.AsSpan(), (byte)propType, ref offset);
        WriteU64(data.AsSpan(), value, ref offset);
        descPadded.CopyTo(data.AsSpan(offset));

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(proposal),
                ReadOnly(pool),
                ReadOnly(lpMint),
                ReadOnly(proposerLp),
                Signer(proposer),
                ReadOnly(SystemProgram.ProgramIdKey)
            },
            Data = data
        };
    }

    /// <summary>
    /// Vote on a proposal.
    /// Accounts: [vote_record(w), proposal(w), pool, lp_mint, voter_lp, voter(s)]
    /// </summary>
    public static TransactionInstruction Vote(
        PublicKey voteRecord,
        PublicKey proposal,
        PublicKey pool,
        PublicKey lpMint,
        PublicKey voterLp,
        PublicKey voter,
        bool voteFor)
    {
        var data = new byte[9];
        Discriminators.GovVote.CopyTo(data.AsSpan());
        data[8] = (byte)(voteFor ? 1 : 0);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(voteRecord),
                Writable(proposal),
                ReadOnly(pool),
                ReadOnly(lpMint),
                ReadOnly(voterLp),
                Signer(voter)
            },
            Data = data
        };
    }

    /// <summary>
    /// Execute a passed proposal.
    /// Accounts: [proposal(w), pool(w), executor(s)]
    /// </summary>
    public static TransactionInstruction ExecuteProposal(
        PublicKey proposal,
        PublicKey pool,
        PublicKey executor)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(proposal),
                Writable(pool),
                Signer(executor)
            },
            Data = Discriminators.GovExec
        };
    }

    /// <summary>
    /// Cancel a proposal.
    /// Accounts: [proposal(w), proposer(s)]
    /// </summary>
    public static TransactionInstruction CancelProposal(
        PublicKey proposal,
        PublicKey proposer)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(proposal),
                Signer(proposer)
            },
            Data = Discriminators.GovCncl
        };
    }

    // ============================================================================
    // Circuit Breaker Instructions
    // ============================================================================

    /// <summary>
    /// Configure circuit breaker parameters.
    /// Accounts: [pool(w), authority(s)]
    /// </summary>
    public static TransactionInstruction SetCircuitBreaker(
        PublicKey pool,
        PublicKey authority,
        ushort priceDevBps,
        byte volumeMult,
        uint cooldownSlots)
    {
        var data = new byte[15];
        Discriminators.SetCb.CopyTo(data.AsSpan());
        int offset = 8;
        BitConverter.TryWriteBytes(data.AsSpan(offset, 2), priceDevBps);
        offset += 2;
        data[offset++] = volumeMult;
        BitConverter.TryWriteBytes(data.AsSpan(offset, 4), cooldownSlots);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(authority)
            },
            Data = data
        };
    }

    /// <summary>
    /// Reset triggered circuit breaker.
    /// Accounts: [pool(w), authority(s)]
    /// </summary>
    public static TransactionInstruction ResetCircuitBreaker(
        PublicKey pool,
        PublicKey authority)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Signer(authority)
            },
            Data = Discriminators.ResetCb
        };
    }

    // ============================================================================
    // Flash Loan Instructions
    // ============================================================================

    /// <summary>
    /// Initiate a flash loan.
    /// Accounts: [pool(w), vault0(w), vault1(w), receiver0(w), receiver1(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction FlashLoan(
        PublicKey pool,
        PublicKey vault0,
        PublicKey vault1,
        PublicKey receiver0,
        PublicKey receiver1,
        PublicKey user,
        ulong amount0,
        ulong amount1,
        PublicKey? tokenProgram = null)
    {
        var data = new byte[24];
        Discriminators.FlashLoan.CopyTo(data.AsSpan());
        int offset = 8;
        WriteU64(data.AsSpan(), amount0, ref offset);
        WriteU64(data.AsSpan(), amount1, ref offset);

        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vault0),
                Writable(vault1),
                Writable(receiver0),
                Writable(receiver1),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = data
        };
    }

    /// <summary>
    /// Repay flash loan.
    /// Accounts: [pool(w), vault0(w), vault1(w), payer0(w), payer1(w), user(s), token_program]
    /// </summary>
    public static TransactionInstruction FlashRepay(
        PublicKey pool,
        PublicKey vault0,
        PublicKey vault1,
        PublicKey payer0,
        PublicKey payer1,
        PublicKey user,
        PublicKey? tokenProgram = null)
    {
        return new TransactionInstruction
        {
            ProgramId = Constants.ProgramId,
            Keys = new List<AccountMeta>
            {
                Writable(pool),
                Writable(vault0),
                Writable(vault1),
                Writable(payer0),
                Writable(payer1),
                Signer(user),
                ReadOnly(tokenProgram ?? Constants.TokenProgramId)
            },
            Data = Discriminators.FlashRepay
        };
    }
}
