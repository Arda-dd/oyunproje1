using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Pot on a stove. Potato in → cooks → take the soup out before it burns.
    /// Burnt soup must be cleaned out (interact empty-handed).
    /// </summary>
    public sealed class StoveStation : Station
    {
        [SerializeField] private float cookDuration = 6f;
        [SerializeField] private float burnDelay = 6f;
        [SerializeField] private ItemView itemView;
        [SerializeField] private ProgressBarView progressBar;

        private CookingPot _pot;

        public override StationKind Kind => StationKind.Stove;
        public override ItemType StoredItem => Pot.Contents;
        public CookingPot Pot => _pot ?? (_pot = CreatePot());

        private CookingPot CreatePot()
        {
            var pot = new CookingPot(cookDuration, burnDelay);
            pot.Burned += OnBurned;
            return pot;
        }

        private void Start()
        {
            Refresh();
        }

        public override bool TryInteract(Chef chef)
        {
            if (Pot.CanAccept(chef.HeldItem))
            {
                Pot.TryAdd(chef.TakeHeldItem());
                Refresh();
                return true;
            }

            if (!chef.IsHoldingSomething && Pot.State == PotState.Cooked)
            {
                Pot.TryTakeSoup();
                chef.GiveItem(ItemType.Soup);
                Refresh();
                return true;
            }

            if (!chef.IsHoldingSomething && Pot.State == PotState.Burnt)
            {
                Pot.Empty();
                Refresh();
                return true;
            }

            return false;
        }

        private void Update()
        {
            if (Pot.State == PotState.Empty || Pot.State == PotState.Burnt) return;
            Pot.Tick(Time.deltaTime);
            Refresh();
        }

        private void OnBurned()
        {
            RoundManager round = RoundManager.Instance;
            if (round != null) round.ReportBurned(Side);
        }

        private void Refresh()
        {
            if (itemView != null) itemView.SetItem(Pot.Contents);
            if (progressBar == null) return;
            switch (Pot.State)
            {
                case PotState.Cooking:
                    progressBar.Show(Pot.CookProgress, new Color(0.95f, 0.8f, 0.2f));
                    break;
                case PotState.Cooked:
                    // Remaining time before burning, shrinking red bar.
                    progressBar.Show(Pot.TimeUntilBurn / Pot.BurnDelay, new Color(0.9f, 0.2f, 0.15f));
                    break;
                default:
                    progressBar.Hide();
                    break;
            }
        }
    }
}
