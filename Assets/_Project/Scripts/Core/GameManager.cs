using System;
using UnityEngine;
using TheLastGuest.Player;

namespace TheLastGuest.Core
{
    public enum GameState { MainMenu, Playing, Paused, Dialogue, Accusation, Ending, GameOver }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerLook playerLook;

        public GameState State { get; private set; } = GameState.Playing;
        public event Action<GameState> OnStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void SetState(GameState newState)
        {
            if (State == newState) return;
            State = newState;

            // Sadece Playing'de oyuncu yürüyüp etrafa bakabilir
            bool canControl = newState == GameState.Playing;
            if (playerMovement != null) playerMovement.SetMovementEnabled(canControl);
            if (playerLook != null) playerLook.SetLookEnabled(canControl);

            OnStateChanged?.Invoke(newState);
        }
    }
}