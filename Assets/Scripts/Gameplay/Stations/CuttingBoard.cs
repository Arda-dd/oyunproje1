using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Put a tomato on the board and it is chopped while the chef stays next to it.
    /// Walking away pauses chopping; interact again (empty-handed) to resume.
    /// </summary>
    public sealed class CuttingBoard : Station
    {
        [SerializeField] private float chopDuration = 2f;
        [SerializeField] private ItemView itemView;
        [SerializeField] private ProgressBarView progressBar;

        private ItemType _item = ItemType.None;
        private float _progress;
        private Chef _worker;

        public override StationKind Kind => StationKind.CuttingBoard;
        public override ItemType StoredItem => _item;
        public float ChopProgress => chopDuration > 0f ? _progress / chopDuration : 1f;
        public Chef Worker => _worker;

        private void Start()
        {
            Refresh();
        }

        public override bool TryInteract(Chef chef)
        {
            if (_item == ItemType.None && ItemTypes.IsIngredient(chef.HeldItem))
            {
                _item = chef.TakeHeldItem();
                _progress = 0f;
                if (_item == ItemType.Tomato) SetWorker(chef);
                Refresh();
                return true;
            }

            if (_item == ItemType.Tomato && !chef.IsHoldingSomething)
            {
                SetWorker(chef);
                return true;
            }

            if (_item != ItemType.None && _item != ItemType.Tomato && !chef.IsHoldingSomething)
            {
                chef.GiveItem(_item);
                _item = ItemType.None;
                Refresh();
                return true;
            }

            return false;
        }

        public override bool TryDestroyStoredIngredient()
        {
            if (!ItemTypes.IsIngredient(_item)) return false;
            _item = ItemType.None;
            _progress = 0f;
            SetWorker(null);
            Refresh();
            return true;
        }

        private void Update()
        {
            if (_worker == null) return;
            if (_item != ItemType.Tomato || !_worker.IsInRangeOf(this) || _worker.IsHoldingSomething)
            {
                SetWorker(null);
                return;
            }

            _progress += Time.deltaTime;
            if (_progress >= chopDuration)
            {
                _item = ItemType.ChoppedTomato;
                _progress = 0f;
                SetWorker(null);
            }
            Refresh();
        }

        private void SetWorker(Chef chef)
        {
            if (_worker != null) _worker.IsWorking = false;
            _worker = chef;
            if (_worker != null) _worker.IsWorking = true;
        }

        private void Refresh()
        {
            if (itemView != null) itemView.SetItem(_item);
            if (progressBar == null) return;
            if (_item == ItemType.Tomato && _progress > 0f) progressBar.Show(ChopProgress, new Color(0.3f, 0.9f, 0.3f));
            else progressBar.Hide();
        }
    }
}
