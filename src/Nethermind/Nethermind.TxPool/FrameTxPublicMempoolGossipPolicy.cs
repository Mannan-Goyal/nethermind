// SPDX-FileCopyrightText: 2026 Demerzel Solutions Limited
// SPDX-License-Identifier: LGPL-3.0-only

using Nethermind.Core;

namespace Nethermind.TxPool;

/// <summary>Keeps EIP-8141 frame transactions outside the public mempool rules off the wire.</summary>
/// <remarks>EIP-8141 lets a node accept such a transaction locally or privately but not propagate it through the public
/// mempool, so the ones <see cref="ITxPoolConfig.FrameTxPaymastersEnabled"/> admits stay pending here and are never
/// announced or broadcast. A light blob record has no frames and answers from the paymaster it persisted; the pool
/// refuses a blob-carrying one paid by its sender that is outside the rules for that reason.</remarks>
public sealed class FrameTxPublicMempoolGossipPolicy : ITxGossipPolicy
{
    public static readonly FrameTxPublicMempoolGossipPolicy Instance = new();

    public bool ShouldGossipTransaction(Transaction tx) =>
        !tx.SupportsFrames
        || (tx.Frames is null ? tx.PersistedPaymaster is null : FrameTxValidation.HasPublicMempoolPrefix(tx));
}
