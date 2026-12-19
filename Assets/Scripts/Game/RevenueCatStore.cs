using System;
using System.Collections.Generic;
using NuggetCreek.Core;
using UnityEngine;

namespace NuggetCreek.Game
{
    /// <summary>
    /// Google Play Billing through RevenueCat (roadmap 3.5). Prices come from the store in
    /// the player's currency; the catalog's USD cents are only a fallback until they load.
    /// Receipts are validated by RevenueCat; the session still grants each transaction once.
    /// </summary>
    public sealed class RevenueCatStore : IStore
    {
        const string InApp = "inapp";
        const float FirstRetrySeconds = 15;
        const float MaxRetrySeconds = 240;

        /// <summary>The purchase whose answer has not come back yet: "product id|unix seconds".</summary>
        const string OpenPurchaseKey = "nc_open_purchase";

        /// <summary>
        /// Store time (UTC ticks) of the newest purchase already dealt with. Only a later one can be
        /// recovered, whatever the phone's clock says, so nothing is ever granted twice.
        /// </summary>
        const string SettledUntilKey = "nc_purchases_settled";

        /// <summary>The phone's clock may run ahead of the store's by this much.</summary>
        const double ClockSlackSeconds = 600;

        readonly Purchases purchases;
        readonly string apiKey;
        readonly int createdFrame;
        readonly Dictionary<string, Purchases.StoreProduct> products = new Dictionary<string, Purchases.StoreProduct>();
        readonly List<Action<IReadOnlyList<string>>> waitingRestores = new List<Action<IReadOnlyList<string>>>();
        bool configured;
        bool productsLoading;
        bool restoring;
        bool restored;
        float retryIn;
        float retryWait = FirstRetrySeconds;
        ShopItem pending;

        public bool IsBusy => pending != null;

        /// <summary>What the account owns, once at launch; tried again until the store answers.</summary>
        public Action<IReadOnlyList<string>> AutoRestored { get; set; }

        /// <summary>A purchase that was paid while the game was not there to hear it, with its transaction id.</summary>
        public Action<ShopItem, string> Recovered { get; set; }

        public RevenueCatStore(GameObject host, string apiKey)
        {
            purchases = host.AddComponent<Purchases>();
            // Configured from code, so the key is not kept in the scene.
            purchases.useRuntimeSetup = true;
            this.apiKey = apiKey;
            // Purchases creates its platform wrapper in Start(), so Configure has to wait until
            // that has run: calling it in the frame the component is added throws a
            // NullReferenceException inside the SDK.
            createdFrame = Time.frameCount;
        }

        public void Tick(float deltaSeconds)
        {
            if (Time.frameCount <= createdFrame)
                return;
            if (!configured)
            {
                configured = true;
                purchases.Configure(Purchases.PurchasesConfiguration.Builder.Init(apiKey).Build());
                foreach (Action<IReadOnlyList<string>> onOwned in waitingRestores)
                    Restore(onOwned);
                waitingRestores.Clear();
            }
            if (productsLoading || restoring || pending != null || (products.Count > 0 && restored))
                return;
            retryIn -= deltaSeconds;
            if (retryIn > 0 || Application.internetReachability == NetworkReachability.NotReachable)
                return;
            retryIn = retryWait;
            retryWait = Mathf.Min(MaxRetrySeconds, retryWait * 2);
            if (products.Count == 0)
                LoadProducts();
            if (!restored)
                AutoRestore();
        }

        void AutoRestore()
        {
            restoring = true;
            Restore(owned =>
            {
                restoring = false;
                if (owned == null)
                    return;
                restored = true;
                AutoRestored?.Invoke(owned);
            });
        }

        void LoadProducts()
        {
            productsLoading = true;
            var ids = new List<string>();
            foreach (ShopItem item in ShopCatalog.Items)
                ids.Add(item.Id);
            purchases.GetProducts(ids.ToArray(), (list, error) =>
            {
                productsLoading = false;
                if (error != null)
                {
                    Debug.LogWarning($"[Store] products failed: {error.Message}");
                    return;
                }
                foreach (Purchases.StoreProduct product in list)
                    products[product.Identifier] = product;
                Debug.Log($"[Store] {products.Count} products loaded");
            }, InApp);
        }

        public string PriceText(ShopItem item) =>
            products.TryGetValue(item.Id, out Purchases.StoreProduct product) && !string.IsNullOrEmpty(product.PriceString)
                ? product.PriceString
                : "$" + (item.PriceCents / 100.0).ToString("0.00");

        public void Purchase(ShopItem item, Action<StoreResult> onFinished)
        {
            if (IsBusy || item == null)
            {
                onFinished?.Invoke(StoreResult.Failed("busy"));
                return;
            }
            if (!configured)
            {
                onFinished?.Invoke(StoreResult.Failed("not_ready"));
                return;
            }
            pending = item;
            PlayerPrefs.SetString(OpenPurchaseKey, item.Id + "|" + DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            PlayerPrefs.Save();
            purchases.PurchaseProduct(item.Id, result =>
            {
                pending = null;
                if (result.UserCancelled)
                {
                    CloseOpenPurchase();
                    onFinished?.Invoke(StoreResult.Failed("cancelled"));
                    return;
                }
                if (result.Error != null || result.StoreTransaction == null)
                {
                    Debug.LogWarning($"[Store] purchase failed: {result.Error?.Message}");
                    onFinished?.Invoke(StoreResult.Failed(result.Error?.ReadableErrorCode ?? "error"));
                    return;
                }
                products.TryGetValue(item.Id, out Purchases.StoreProduct product);
                onFinished?.Invoke(new StoreResult(true, result.StoreTransaction.TransactionIdentifier,
                    product?.Price ?? 0, product?.CurrencyCode));
                // Only now: the purchase has been granted and saved. After an error it stays open,
                // because a slow payment can still go through.
                SettleUntilNewest(result.CustomerInfo?.NonSubscriptionTransactions);
                CloseOpenPurchase();
            }, InApp);
        }

        static void CloseOpenPurchase()
        {
            PlayerPrefs.DeleteKey(OpenPurchaseKey);
            PlayerPrefs.Save();
        }

        static DateTime SettledUntil =>
            long.TryParse(PlayerPrefs.GetString(SettledUntilKey, ""), out long ticks) ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.MinValue;

        static void SettleUntilNewest(List<Purchases.StoreTransaction> bought)
        {
            if (bought == null)
                return;
            DateTime newest = SettledUntil;
            foreach (Purchases.StoreTransaction transaction in bought)
                if (transaction.PurchaseDate.ToUniversalTime() > newest)
                    newest = transaction.PurchaseDate.ToUniversalTime();
            PlayerPrefs.SetString(SettledUntilKey, newest.Ticks.ToString());
        }

        /// <summary>
        /// Grants the one purchase that was still open when the game last closed, if the store lists
        /// it as paid since. Older purchases are never granted: consumables do not come back.
        /// </summary>
        void RecoverOpenPurchase(List<Purchases.StoreTransaction> bought)
        {
            if (pending != null)
                return;
            string[] open = PlayerPrefs.GetString(OpenPurchaseKey, "").Split('|');
            if (open.Length != 2 || !long.TryParse(open[1], out long startedAt))
            {
                SettleUntilNewest(bought);
                return;
            }
            ShopItem item = ShopCatalog.Find(open[0]);
            DateTime earliest = DateTimeOffset.FromUnixTimeSeconds(startedAt).UtcDateTime.AddSeconds(-ClockSlackSeconds);
            if (SettledUntil > earliest)
                earliest = SettledUntil;
            foreach (Purchases.StoreTransaction transaction in bought)
            {
                if (item == null || transaction.ProductIdentifier != item.Id || transaction.PurchaseDate.ToUniversalTime() <= earliest)
                    continue;
                Recovered?.Invoke(item, transaction.TransactionIdentifier);
                SettleUntilNewest(bought);
                CloseOpenPurchase();
                return;
            }
        }

        public void Restore(Action<IReadOnlyList<string>> onOwned)
        {
            if (!configured)
            {
                waitingRestores.Add(onOwned);
                return;
            }
            purchases.RestorePurchases((info, error) =>
            {
                if (error != null || info == null)
                {
                    Debug.LogWarning($"[Store] restore failed: {error?.Message}");
                    onOwned?.Invoke(null);
                    return;
                }
                List<Purchases.StoreTransaction> bought = info.NonSubscriptionTransactions ?? new List<Purchases.StoreTransaction>();
                RecoverOpenPurchase(bought);
                // One entry per purchase, so what repeated packs cost adds up again.
                var owned = new List<string>();
                foreach (Purchases.StoreTransaction transaction in bought)
                    owned.Add(transaction.ProductIdentifier);
                foreach (string id in info.AllPurchasedProductIdentifiers ?? new List<string>())
                    if (!owned.Contains(id))
                        owned.Add(id);
                onOwned?.Invoke(owned);
            });
        }
    }

    /// <summary>
    /// RevenueCat public SDK keys (safe to ship). Google is the Play Store app of the
    /// "Nugget Creek" RevenueCat project. An empty key falls back to the fake store.
    /// </summary>
    static class RevenueCatKeys
    {
        public const string Google = "goog_mWhitbEBVTgJlGnDnbVguSbTkkl";
    }
}
