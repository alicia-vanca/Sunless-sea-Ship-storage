using System;
using System.Collections.Generic;
using System.Linq;
using FailBetter.Core;
using FailBetter.Core.QAssoc;
using Sunless.Game.ApplicationProviders;
using Sunless.Game.Data.SNRepositories;
using Sunless.Game.Entities;

namespace ShipStorage
{
    // Mọi thay đổi trên nhân vật: ghi nhận tàu đang lái, cất, lấy ra.
    internal static class Fleet
    {
        internal static SunlessCharacter Captain { get { return GameProvider.Instance.CurrentCharacter; } }

        private static Quality[] Slots
        {
            get
            {
                return new[] { WellKnownQualityProvider.Forward, WellKnownQualityProvider.Aft, WellKnownQualityProvider.Deck,
                    WellKnownQualityProvider.Bridge, WellKnownQualityProvider.Auxiliary, WellKnownQualityProvider.Engines };
            }
        }

        internal static bool TryLoad(out List<StoredShip> ships) { return Store.TryRead(Captain.Description, out ships); }

        internal static void Save(List<StoredShip> ships) { Captain.Description = Store.Write(ships); }

        // Không dùng Repository.Get: gặp ID lạ là game thoát về màn hình chính.
        internal static Quality Find(int id)
        {
            return QualityRepository.Instance.GetAll().FirstOrDefault(q => q.Id == id);
        }

        internal static CharacterQPossession Owned(int id)
        {
            return Captain.QualitiesPossessedList.FirstOrDefault(p => p.AssociatedQuality != null && p.AssociatedQuality.Id == id);
        }

        internal static Quality CurrentShip
        {
            get
            {
                var slot = Owned(WellKnownQualityProvider.Ship.Id);
                return slot == null || slot.EquippedPossession == null ? null : slot.EquippedPossession.AssociatedQuality;
            }
        }

        internal static StoredShip Describe(Quality ship)
        {
            var owned = Owned(ship.Id);
            var record = new StoredShip
            {
                Id = ship.Id,
                Hull = Math.Max(1, Captain.GetEffectiveQualityLevel(WellKnownQualityProvider.Hull)),
                Name = (owned == null ? null : owned.Name) ?? ""
            };
            foreach (var slot in Slots)
            {
                var place = Owned(slot.Id);
                if (place == null || place.Level < 1) continue;
                record.Gear[slot.Id] = place.EquippedPossession == null ? 0 : place.EquippedPossession.AssociatedQuality.Id;
            }
            return record;
        }

        // Game không tự xoá tên tàu khi bỏ tàu, nên tàu mới cùng loại sẽ mang tên cũ nếu không xoá ở đây.
        internal static void ClearName(Quality ship)
        {
            var owned = Owned(ship.Id);
            if (owned != null) owned.Name = null;
        }

        // Số thuyền viên sẽ mất nếu đổi sang tàu này. Đổi tàu chỉ thay phần chỗ ở do thân tàu cộng vào.
        internal static int CrewLost(Quality next)
        {
            int room = StatAboard(next, WellKnownQualityProvider.Quarters);
            return Math.Max(0, Captain.GetEffectiveQualityLevel(WellKnownQualityProvider.Crew) - Math.Max(0, room));
        }

        internal static int MaxHull(Quality ship) { return StatAboard(ship, WellKnownQualityProvider.MaxHull); }

        // Chỉ số của thuyền trưởng nếu đang lái tàu này thay cho tàu hiện tại.
        private static int StatAboard(Quality ship, Quality stat)
        {
            return Captain.GetEffectiveQualityLevel(stat) - Bonus(CurrentShip, stat) + Bonus(ship, stat);
        }

        private static int Bonus(Quality ship, Quality stat)
        {
            return ship == null ? 0 : ship.Enhancements.Where(e => e.AssociatedQuality != null && e.AssociatedQuality.Id == stat.Id).Sum(e => e.Level);
        }

        internal static void TakeOut(int index)
        {
            List<StoredShip> ships;
            if (!TryLoad(out ships) || index < 0 || index >= ships.Count) return;
            var wanted = ships[index];
            var next = Find(wanted.Id);
            var current = CurrentShip;
            if (next == null || current == null) return;

            ships[index] = Describe(current);
            Save(ships);
            ClearName(current);
            Captain.AcquireQualityAtExplicitLevel(current, 0);
            Captain.AcquireQualityAtExplicitLevel(next, 1);
            Owned(next.Id).Name = wanted.Name == "" ? null : wanted.Name;
            ShipyardProvider.Instance.SwapShip(next, null, true);
            Refit(wanted);

            // SwapShip luôn hồi đầy vỏ tàu. Trả lại đúng mức lúc cất để không thành sửa tàu miễn phí.
            int max = Captain.GetEffectiveQualityLevel(WellKnownQualityProvider.MaxHull);
            Captain.AcquireQualityAtExplicitLevel(WellKnownQualityProvider.Hull, Math.Max(1, Math.Min(wanted.Hull, max)));
            var boat = NavigationProvider.Instance.Boat;
            boat.MaxHullAffordable = boat.MaxHull;
            boat.UpdateShipQualities();
        }

        private static void Refit(StoredShip ship)
        {
            foreach (var gear in ship.Gear)
            {
                var slot = Owned(gear.Key);
                if (slot == null || slot.Level < 1) continue;
                var fitted = slot.EquippedPossession == null ? null : slot.EquippedPossession.AssociatedQuality;
                if (gear.Value == 0)
                {
                    if (fitted != null) Captain.UnequipThing(fitted, true);
                    continue;
                }
                var item = Owned(gear.Value);
                // Món đã bán hoặc mất thì giữ nguyên món đang gắn.
                if (item == null || item.Level < 1 || (fitted != null && fitted.Id == gear.Value)) continue;
                Captain.EquipThing(item.AssociatedQuality);
            }
        }
    }
}
