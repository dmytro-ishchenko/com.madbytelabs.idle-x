using System;
using System.Collections.Generic;
using System.Linq;
using Data.Enum;
using Data.Persistent;
using UnityEngine;

namespace Data.Restoration
{
    public enum DeliveryResult
    {
        Ready, NotRunning, StaleQuote, RequirementsNotMet, InsufficientStock, ProtectedReserve,
        SaveFailed, Contributed, Completed
    }

    public readonly struct DeliveryProgress
    {
        public GameResourceType Resource { get; }
        public double Current { get; }
        public int Required { get; }
        public int Contributed { get; }
        public int Reserve { get; }
        public int Remaining => Math.Max(0, Required - Contributed);
        public bool Met => Remaining == 0 || Current >= (double)Remaining + Reserve;

        internal DeliveryProgress(ResourceAmount rule, double current, int contributed, int reserve)
        {
            Resource = rule.Resource;
            Current = current;
            Required = rule.Amount;
            Contributed = contributed;
            Reserve = reserve;
        }
    }

    // A quote fixes the maximum debit the player sees. A later tick may add stock but cannot increase it.
    public sealed class RestorationQuote
    {
        public string ObjectiveId { get; }
        public IReadOnlyList<DeliveryProgress> Balances { get; }
        public IReadOnlyList<(GameResourceType Resource, int Amount)> Payment { get; }
        public DeliveryResult Result { get; }
        public bool CompletesObjective { get; }

        private readonly int m_version;
        private readonly string m_terms;
        private readonly string m_receiptId = Guid.NewGuid().ToString("N");

        internal RestorationQuote(RestorationObjective goal, RestorationStatus status, int version)
        {
            ObjectiveId = goal.Id;
            Balances = status.Delivery;
            m_version = version;
            m_terms = JsonUtility.ToJson(goal);
            var amounts = new List<(GameResourceType, int)>();
            Payment = amounts.AsReadOnly();
            if (!status.RequirementsMet)
            {
                Result = DeliveryResult.RequirementsNotMet;
                return;
            }

            foreach (var line in Balances)
            {
                int amount = line.Remaining;
                if (goal.AllowPartialDelivery)
                    amount = (int)Math.Min(amount, Math.Max(0, line.Current - line.Reserve));
                if (amount > 0)
                    amounts.Add((line.Resource, amount));
            }

            if ((!goal.AllowPartialDelivery && !status.DeliveryAvailable) || amounts.Count == 0)
            {
                Result = Balances.Any(l => l.Remaining > 0 && l.Reserve > 0 && !l.Met && l.Current >= l.Remaining)
                    ? DeliveryResult.ProtectedReserve : DeliveryResult.InsufficientStock;
                return;
            }
            Result = DeliveryResult.Ready;
            CompletesObjective = status.DeliveryAvailable;
        }

        // Only the candidate checkpoint is modified. A rejection or disk failure discards all its changes.
        internal DeliveryResult Stage(SaveModel city, RestorationObjective goal, RestorationStatus live, int version)
        {
            if (version != m_version || goal.Id != ObjectiveId || JsonUtility.ToJson(goal) != m_terms ||
                city.Restoration.Receipts.Exists(r => r.Id == m_receiptId))
                return DeliveryResult.StaleQuote;
            if (Result != DeliveryResult.Ready)
                return Result;
            if (!live.RequirementsMet)
                return DeliveryResult.RequirementsNotMet;

            var amounts = new List<ResourceAmount>();
            foreach (var (resource, amount) in Payment)
            {
                var line = live.Delivery.First(l => l.Resource == resource);
                if (amount > line.Remaining || line.Reserve < 0)
                    return DeliveryResult.StaleQuote;
                if (line.Current < amount)
                    return DeliveryResult.InsufficientStock;
                if (line.Current - amount < line.Reserve)
                    return DeliveryResult.ProtectedReserve;

                int index = city.Resources.FindIndex(r => r.ResourceType == resource);
                var remaining = (float)(line.Current - amount);
                if (index < 0 || remaining >= line.Current || remaining < line.Reserve)
                    return DeliveryResult.InsufficientStock;
                city.Resources[index] = new ResourceSaveModel(resource, remaining);
                amounts.Add(new ResourceAmount { Resource = resource, Amount = amount });
            }

            city.Restoration.Receipts.Add(new RestorationReceipt
            {
                Id = m_receiptId, ObjectiveId = ObjectiveId, ContentVersion = version,
                TimeMs = city.Time * 1000L + city.Millisecond, Amounts = amounts.ToArray()
            });
            return goal.Delivery.All(d => city.Restoration.Paid(goal.Id, d.Resource) == d.Amount)
                ? DeliveryResult.Completed : DeliveryResult.Contributed;
        }
    }
}
