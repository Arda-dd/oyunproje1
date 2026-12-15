using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Game.Gameplay
{
    /// <summary>
    /// Owns one round: the 150 s clock, scores, the order queue of each chef and the
    /// gameplay events (deliveries, burnt food, round end) other systems listen to.
    /// </summary>
    public sealed class RoundManager : MonoBehaviour
    {
        [SerializeField] private float roundDuration = 150f;
        [SerializeField] private Chef playerChef;
        [SerializeField] private Chef opponentChef;
        [Tooltip("0 = new random order sequence every round.")]
        [SerializeField] private int fixedOrderSeed;
        [Tooltip("Scene objects that react to the end of the round (the result panel).")]
        [SerializeField] private UnityEvent onRoundEnded = new UnityEvent();

        private readonly OrderQueue[] _orders = new OrderQueue[2];
        private readonly List<ItemType> _itemBuffer = new List<ItemType>(16);

        public static RoundManager Instance { get; private set; }

        public RoundClock Clock { get; private set; }
        public ScoreBoard Scores { get; } = new ScoreBoard();
        public bool IsPlaying => Clock != null && !Clock.IsOver;
        public bool IsOver => Clock != null && Clock.IsOver;

        public event Action<ChefSide, Recipe> OrderDelivered;
        public event Action<ChefSide> FoodBurned;
        /// <summary>Argument is the winner, or null on a draw.</summary>
        public event Action<ChefSide?> RoundEnded;
        /// <summary>Inspector version of <see cref="RoundEnded"/>, invoked right after it.</summary>
        public UnityEvent OnRoundEnded => onRoundEnded;

        private void Awake()
        {
            Instance = this;
            Clock = new RoundClock(roundDuration);
            int seed = fixedOrderSeed != 0 ? fixedOrderSeed : Environment.TickCount;
            _orders[(int)ChefSide.Player] = new OrderQueue(seed, RecipeBook.All);
            _orders[(int)ChefSide.Opponent] = new OrderQueue(seed, RecipeBook.All);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Clock.Tick(Time.deltaTime)) EndRound();
        }

        public Chef GetChef(ChefSide side) => side == ChefSide.Player ? playerChef : opponentChef;
        public OrderQueue GetOrders(ChefSide side) => _orders[(int)side];
        public Recipe CurrentRecipe(ChefSide side) => _orders[(int)side].Current;

        public bool TryDeliver(Chef chef)
        {
            if (!IsPlaying || chef == null) return false;
            Recipe recipe = CurrentRecipe(chef.Side);
            if (chef.HeldItem != recipe.FinalItem) return false;

            chef.TakeHeldItem();
            Scores.Add(chef.Side, recipe.Points);
            _orders[(int)chef.Side].Advance();
            OrderDelivered?.Invoke(chef.Side, recipe);
            return true;
        }

        public void ReportBurned(ChefSide side)
        {
            FoodBurned?.Invoke(side);
        }

        /// <summary>Held item + every station's content on one side.</summary>
        public List<ItemType> CollectItemsOnSide(ChefSide side, List<ItemType> buffer)
        {
            buffer.Clear();
            Chef chef = GetChef(side);
            if (chef != null) buffer.Add(chef.HeldItem);
            foreach (Station station in Station.All)
                if (station.Side == side) buffer.Add(station.StoredItem);
            return buffer;
        }

        public int CompletedSteps(ChefSide side) =>
            RecipeProgress.CompletedSteps(CurrentRecipe(side), CollectItemsOnSide(side, _itemBuffer));

        public float RecipeProgressNormalized(ChefSide side) =>
            RecipeProgress.Normalized(CurrentRecipe(side), CollectItemsOnSide(side, _itemBuffer));

        public RecipeStep NextStep(ChefSide side) =>
            RecipeProgress.NextStep(CurrentRecipe(side), CollectItemsOnSide(side, _itemBuffer));

        private void EndRound()
        {
            if (playerChef != null) playerChef.MovementLocked = true;
            if (opponentChef != null) opponentChef.MovementLocked = true;
            RoundEnded?.Invoke(Scores.Leader);
            onRoundEnded.Invoke();
        }

        public void RestartRound()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
