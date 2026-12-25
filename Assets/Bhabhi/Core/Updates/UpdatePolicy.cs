namespace Bhabhi.Core.Updates
{
    /// <summary>What the app store reports. The Android side uses the same numbers.</summary>
    public enum StoreState { None, Available, Downloading, Ready, Interrupted, Declined }

    /// <summary>What the home screen should ask.</summary>
    public enum UpdatePrompt { None, Offer, Require, Restart }

    /// <summary>The app store's update service. Reading it never waits; without a connection the state stays None.</summary>
    public interface IStoreUpdate
    {
        StoreState State { get; }

        /// <summary>Set for each release: 0-1 is never mentioned, 2-3 is offered, 4-5 is required.</summary>
        int Priority { get; }

        /// <summary>Version code of the newer release.</summary>
        int Version { get; }

        void Check();

        /// <summary>A required update covers the app until it is done; an offered one downloads while the player goes on.</summary>
        void Start(bool required);

        /// <summary>Restarts the app on the downloaded version.</summary>
        void Install();
    }

    public static class UpdatePolicy
    {
        /// <summary>A postponed update is not mentioned again for this long, unless a newer one comes out.</summary>
        public const int QuietDays = 7;

        private const int OfferFrom = 2;
        private const int RequireFrom = 4;

        public static UpdatePrompt Decide(IStoreUpdate store, int postponedVersion, int postponedDay, int today)
        {
            switch (store.State)
            {
                case StoreState.Ready: return UpdatePrompt.Restart;
                case StoreState.Interrupted: return UpdatePrompt.Require;
                case StoreState.Available when store.Priority >= RequireFrom: return UpdatePrompt.Require;
                case StoreState.Available when store.Priority >= OfferFrom:
                    // A day in the future means the clock was changed; ask then too.
                    bool quiet = postponedVersion == store.Version && today >= postponedDay && today - postponedDay < QuietDays;
                    return quiet ? UpdatePrompt.None : UpdatePrompt.Offer;
                default: return UpdatePrompt.None;
            }
        }
    }
}
