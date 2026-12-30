using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using FailBetter.Core;
using HarmonyLib;
using Sunless.Game.ApplicationProviders;
using Sunless.Game.UI.Components;
using Sunless.Game.UI.Shipyard;
using Sunless.Game.Utilities;
using UnityEngine;
using UnityEngine.UI;

namespace ShipStorage
{
    [BepInPlugin("vi.sunlesssea.khotau", "Ship Storage", "1.0.0")]
    public sealed class ShipStoragePlugin : BaseUnityPlugin
    {
        private const int London = 2;
        private static readonly FieldInfo exchange = AccessTools.Field(typeof(ShipyardProvider), "_exchange");
        private static readonly FieldInfo confirm = AccessTools.Field(typeof(ConfirmDialog), "_confirmButton");
        private static readonly FieldInfo decline = AccessTools.Field(typeof(ConfirmDialog), "_cancelButton");
        private static BepInEx.Logging.ManualLogSource log;
        private static bool buying;

        private void Awake()
        {
            log = Logger;
            try
            {
                foreach (var name in new[] { "_title", "_description", "_pricePanel", "_buyButton" })
                    if (AccessTools.Field(typeof(ShipPanel), name) == null) throw new MissingFieldException("ShipPanel", name);
                if (exchange == null) throw new MissingFieldException("ShipyardProvider", "_exchange");
                if (confirm == null || decline == null) throw new MissingFieldException("ConfirmDialog", "_confirmButton/_cancelButton");
                var patches = new Harmony("vi.sunlesssea.khotau");
                patches.Patch(AccessTools.DeclaredMethod(typeof(ShipyardProvider), "Purchase"),
                    prefix: new HarmonyMethod(typeof(ShipStoragePlugin), "AskToKeep"));
                patches.Patch(AccessTools.GetDeclaredConstructors(typeof(ShipShopPanel), false).Single(),
                    postfix: new HarmonyMethod(typeof(ShipStoragePlugin), "ShowStored"));
                log.LogInfo("Ready.");
            }
            catch (Exception e) { log.LogError("Ship storage is disabled: " + e); }
        }

        private static bool InLondon
        {
            get { var here = (Exchange)exchange.GetValue(ShipyardProvider.Instance); return here != null && here.Id == London; }
        }

        private static GameObject Centre { get { return NavigationProvider.Instance.Anchors.CENTER; } }

        // Trả về true thì game mua như thường, tức là bán tàu cũ.
        private static bool AskToKeep(Availability __0)
        {
            if (buying) return true;
            try
            {
                List<StoredShip> ships;
                var current = Fleet.CurrentShip;
                if (!InLondon || current == null) return true;
                if (!Fleet.TryLoad(out ships)) { log.LogWarning("Character.Description holds unknown data, ship storage is not used."); return true; }
                var trade = ShipyardProvider.Instance.PlayerShip;
                int refund = trade.SaleCurrency.Id == __0.PurchaseQuality.Id ? trade.SaleValue : 0;
                bool canKeep = Fleet.Captain.GetEffectiveQualityLevel(__0.PurchaseQuality) >= __0.Cost;
                int lost = Fleet.CrewLost(__0.Quality);
                var dialog = new ConfirmDialog(Centre, Words.Keep, () => Guard(() => Buy(__0, true)), Words.Cancel, null, Words.KeepTitle,
                    Words.Prices(__0.Cost, __0.Cost - refund, __0.PurchaseQuality.Name, canKeep) + (lost == 0 ? "" : "\n\n" + Words.CrewLost(lost)));
                AddSell(dialog, () => Guard(() => Buy(__0, false)), canKeep);
                return false;
            }
            catch (Exception e) { log.LogError(e); return true; }
        }

        // Hộp thoại của game chỉ có hai nút. Thêm nút bán vào giữa: Thôi, Bán, Giữ.
        private static void AddSell(ConfirmDialog dialog, Action sell, bool canKeep)
        {
            var keep = (Button)confirm.GetValue(dialog);
            var cancel = (Button)decline.GetValue(dialog);
            var row = keep.transform.parent;
            var middle = (GameObject)UnityEngine.Object.Instantiate(cancel.gameObject, row, false);
            middle.name = "Sell";
            var button = middle.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            UnityComponentHelper.OnClick(button, () => { sell(); dialog.Destroy(); }, null);
            middle.GetComponentInChildren<Text>().text = Words.Sell;
            cancel.transform.SetSiblingIndex(0);
            middle.transform.SetSiblingIndex(1);
            keep.transform.SetSiblingIndex(2);
            keep.interactable = canKeep;
        }

        private static void Buy(Availability offer, bool keep)
        {
            var yard = ShipyardProvider.Instance;
            var panel = yard.PlayerShip;
            int sale = panel.SaleValue;
            buying = true;
            try
            {
                if (keep)
                {
                    List<StoredShip> ships;
                    if (!Fleet.TryLoad(out ships)) return;
                    var current = Fleet.CurrentShip;
                    ships.Add(Fleet.Describe(current));
                    Fleet.Save(ships);
                    Fleet.ClearName(current);
                    panel.SaleValue = 0;
                }
                yard.Purchase(offer);
            }
            finally { panel.SaleValue = sale; buying = false; }
        }

        private static void ShowStored(ShipShopPanel __instance)
        {
            try
            {
                List<StoredShip> ships;
                if (!InLondon || !Fleet.TryLoad(out ships)) return;
                int place = 0;
                for (int i = 0; i < ships.Count; i++)
                {
                    var type = Fleet.Find(ships[i].Id);
                    // Loại tàu không còn trong game thì ẩn đi nhưng vẫn giữ trong kho.
                    if (type != null) AddPanel(__instance.InnerGameObject, ships[i], type, i, place++);
                }
            }
            catch (Exception e) { log.LogError(e); }
        }

        private static void AddPanel(GameObject list, StoredShip ship, Quality type, int index, int place)
        {
            var panel = new ShipPanel(list, new Availability { Quality = type, PurchaseQuality = WellKnownQualityProvider.Echo });
            panel.InnerGameObject.name = "StoredShip" + index;
            panel.InnerGameObject.transform.SetSiblingIndex(place);
            Part<Text>(panel, "_title").text = Words.Stored(ship.Name == "" ? type.Name : ship.Name + " (" + type.Name + ")");
            Part<Text>(panel, "_description").text = Words.Hull(ship.Hull, Fleet.MaxHull(type));
            // Nút bấm nằm trong bảng giá nên chỉ ẩn các dòng giá.
            foreach (Transform row in Part<GameObject>(panel, "_pricePanel").transform) row.gameObject.SetActive(row.name == "ButtonBar");
            var button = Part<Button>(panel, "_buyButton");
            button.interactable = true;
            button.GetComponentInChildren<Text>().text = Words.TakeOut;
            button.onClick.RemoveAllListeners();
            UnityComponentHelper.OnClick(button, () => Guard(() => AskToTakeOut(index, type)), null);
        }

        private static void AskToTakeOut(int index, Quality type)
        {
            int lost = Fleet.CrewLost(type);
            if (lost == 0) { TakeOut(index); return; }
            new ConfirmDialog(Centre, Words.Swap, () => Guard(() => TakeOut(index)), Words.Cancel, null, Words.SwapTitle, Words.CrewLost(lost));
        }

        private static void TakeOut(int index)
        {
            Fleet.TakeOut(index);
            ShipyardProvider.Instance.RefreshShopsInterface();
        }

        private static T Part<T>(ShipPanel panel, string name) where T : class
        {
            return (T)AccessTools.Field(typeof(ShipPanel), name).GetValue(panel);
        }

        private static void Guard(Action action)
        {
            try { action(); }
            catch (Exception e) { log.LogError(e); }
        }
    }
}
