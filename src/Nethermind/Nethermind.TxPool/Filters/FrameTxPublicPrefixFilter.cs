// SPDX-FileCopyrightText: 2026 Demerzel Solutions Limited
// SPDX-License-Identifier: LGPL-3.0-only

using System.Threading;
using Nethermind.Core;
using Nethermind.Logging;

namespace Nethermind.TxPool.Filters;

/// <summary>Rejects an EIP-8141 frame transaction whose validation prefix is outside the public mempool structural rules:
/// a deploy frame, a separate pay frame or a proof frame with a contract verifier. A propagation bound, not a validity rule.</summary>
/// <remarks>
/// The verdict reads the frame layout alone, so it runs ahead of proofs, state and simulation. With
/// <see cref="ITxPoolConfig.FrameTxPaymastersEnabled"/> such a transaction is accepted locally and
/// <see cref="FrameTxPublicMempoolGossipPolicy"/> keeps it off the wire, except a blob-carrying one paid by its sender:
/// the blob pool keeps a frameless record, and the policy then sees only the persisted paymaster.
/// </remarks>
internal sealed class FrameTxPublicPrefixFilter(ITxPoolConfig txPoolConfig, ILogger logger) : IIncomingTxFilter
{
    private readonly bool _acceptsLocally = txPoolConfig.FrameTxPaymastersEnabled;

    public AcceptTxResult Accept(MempoolTransaction tx, ref TxFilteringState state, TxHandlingOptions txHandlingOptions)
    {
        if (!tx.SupportsFrames
            || FrameTxValidation.HasPublicMempoolPrefix(tx.Transaction)
            || (_acceptsLocally && (!tx.CarriesBlobs || FrameTxValidation.GetPrefixPaymaster(tx.Transaction) is not null)))
        {
            return AcceptTxResult.Accepted;
        }

        Interlocked.Increment(ref Metrics.PendingTransactionsFrameTxUnrecognizedPrefix);
        if (logger.IsTrace) logger.Trace($"Skipped adding frame transaction {tx.Hash}, its validation prefix is outside the public mempool rules.");
        return AcceptTxResult.FrameTxUnrecognizedPrefix;
    }
}
