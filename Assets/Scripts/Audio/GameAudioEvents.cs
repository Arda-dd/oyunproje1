using System.Collections.Generic;
using Game.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Audio
{
    /// <summary>
    /// Listens to gameplay events in each loaded scene and turns them into sounds.
    /// Lives next to AudioManager; re-binds whenever a scene loads.
    /// </summary>
    [RequireComponent(typeof(AudioManager))]
    public sealed class GameAudioEvents : MonoBehaviour
    {
        private const float ChopInterval = 0.3f;

        private readonly List<Chef> _chefs = new List<Chef>();
        private readonly Dictionary<Chef, float> _chopTimers = new Dictionary<Chef, float>();
        private AudioManager _audio;

        private void Awake()
        {
            _audio = GetComponent<AudioManager>();
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _chefs.Clear();
            _chopTimers.Clear();

            RoundManager round = RoundManager.Instance;
            if (round != null)
            {
                round.OrderDelivered += (side, recipe) => _audio.Play(SoundId.Deliver);
                round.FoodBurned += side => _audio.Play(SoundId.Burn);
                round.RoundEnded += winner => _audio.Play(SoundId.RoundEnd);
            }

            foreach (Chef chef in FindObjectsByType<Chef>(FindObjectsSortMode.None))
            {
                _chefs.Add(chef);
                chef.Interacted += OnInteracted;
            }

            foreach (StoveStation stove in FindObjectsByType<StoveStation>(FindObjectsSortMode.None))
                stove.Pot.Cooked += () => _audio.Play(SoundId.Cooked);

            SabotageSystem sabotage = FindAnyObjectByType<SabotageSystem>();
            if (sabotage != null)
            {
                sabotage.SabotageAttempted += OnSabotage;
                sabotage.OilStepped += () => _audio.Play(SoundId.Slip);
            }
        }

        private void Update()
        {
            foreach (Chef chef in _chefs)
            {
                if (chef == null || !chef.IsWorking)
                {
                    if (chef != null) _chopTimers[chef] = 0f;
                    continue;
                }

                _chopTimers.TryGetValue(chef, out float timer);
                timer -= Time.deltaTime;
                if (timer <= 0f)
                {
                    _audio.Play(SoundId.Chop);
                    timer = ChopInterval;
                }
                _chopTimers[chef] = timer;
            }
        }

        private void OnInteracted(Station station)
        {
            switch (station.Kind)
            {
                case StationKind.IngredientCrate: _audio.Play(SoundId.Pickup); break;
                case StationKind.CuttingBoard: _audio.Play(SoundId.Plate); break;
                case StationKind.Stove: _audio.Play(SoundId.Pot); break;
                case StationKind.PlateStation: _audio.Play(SoundId.Plate); break;
                case StationKind.Counter: _audio.Play(SoundId.Plate); break;
                case StationKind.TrashBin: _audio.Play(SoundId.Trash); break;
                // DeliveryWindow is covered by RoundManager.OrderDelivered.
            }
        }

        private void OnSabotage(SabotageType type, ActionOutcome outcome)
        {
            if (outcome == ActionOutcome.Wasted) return;
            switch (type)
            {
                case SabotageType.FlourThrow: _audio.Play(SoundId.Throw); break;
                case SabotageType.Freeze: _audio.Play(SoundId.Freeze); break;
                case SabotageType.OilSpill: _audio.Play(SoundId.Oil); break;
                case SabotageType.StealIngredient: _audio.Play(SoundId.Steal); break;
                case SabotageType.LightsOut: _audio.Play(SoundId.LightsOut); break;
                case SabotageType.ReverseControls: _audio.Play(SoundId.ReverseControls); break;
            }
        }
    }
}
