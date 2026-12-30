using BepInEx.Bootstrap;

namespace ShipStorage
{
    // Mặc định tiếng Anh. Chỉ dùng tiếng Việt khi mod Việt hoá đang chạy.
    internal static class Words
    {
        // Hỏi lúc hiện chữ, khi mọi plugin đã nạp xong, nên không phụ thuộc thứ tự nạp.
        private static bool Vietnamese
        {
            get
            {
                BepInEx.PluginInfo mod;
                return Chainloader.PluginInfos.TryGetValue("vi.sunlesssea.display", out mod) && mod.Instance != null;
            }
        }

        private static string Pick(string english, string vietnamese) { return Vietnamese ? vietnamese : english; }

        internal static string KeepTitle { get { return Pick("Your old ship", "Tàu cũ thì sao?"); } }
        internal static string Keep { get { return Pick("Store", "Giữ"); } }
        internal static string Sell { get { return Pick("Sell", "Bán"); } }
        internal static string SwapTitle { get { return Pick("Swap ships?", "Đổi tàu?"); } }
        internal static string Swap { get { return Pick("Swap", "Đổi tàu"); } }
        internal static string Cancel { get { return Pick("Cancel", "Thôi"); } }
        internal static string TakeOut { get { return Pick("Swap", "Đổi tàu"); } }

        // Tiếng Anh của game viết "1 Echo" nhưng "500 Echoes".
        private static string Money(int amount, string currency)
        {
            return amount + " " + (currency == "Echo" && amount != 1 ? "Echoes" : currency);
        }

        // net âm là được trả lại tiền thừa.
        internal static string Prices(int full, int net, string currency, bool canKeep)
        {
            string sell = net >= 0 ? Pick("pay ", "trả ") + Money(net, currency) : Pick("receive ", "nhận lại ") + Money(-net, currency);
            return Pick("Sell: ", "Bán tàu cũ: ") + sell + ".\n"
                + Pick("Store: pay ", "Giữ tàu cũ: trả ") + Money(full, currency) + "."
                + (canKeep ? "" : Pick(" You cannot afford this.", " Bạn không đủ tiền."));
        }

        internal static string CrewLost(int lost)
        {
            return Vietnamese ? "Tàu mới không đủ chỗ: " + lost + " thuyền viên sẽ phải rời tàu."
                : "The new ship has too few quarters: " + lost + (lost == 1 ? " crew member" : " crew") + " will have to leave.";
        }

        internal static string Stored(string ship) { return Pick("In storage: ", "Trong kho: ") + ship; }

        internal static string Hull(int now, int max) { return Pick("Hull condition: ", "Tình trạng thân tàu: ") + now + " / " + max; }
    }
}
