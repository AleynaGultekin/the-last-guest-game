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

        private void OnDestroy()
        {
            if (Instance == this) Time.timeScale = 1f;   // Sahne değişince oyun donuk kalmasın
        }

        public void SetState(GameState newState)
        {
            if (State == newState) return;
            State = newState;

            // Sadece Playing'de oyuncu yürüyüp etrafa bakabilir
            bool canControl = newState == GameState.Playing;
            if (playerMovement != null) playerMovement.SetMovementEnabled(canControl);
            if (playerLook != null) playerLook.SetLookEnabled(canControl);

            // Diyalog, pause ve Game Over'da dünya durur (NPC'ler, sayaçlar). GDD 7.4: LLM beklerken gizlilik bozulmaz.
            // Not: Bu durumlarda çalışan UI ve coroutine'ler unscaled time / WaitForSecondsRealtime kullanmalı.
            Time.timeScale = newState == GameState.Playing ? 1f : 0f;

            OnStateChanged?.Invoke(newState);
        }
    }
}