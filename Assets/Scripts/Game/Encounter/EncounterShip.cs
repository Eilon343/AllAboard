using UnityEngine;

/// <summary>
/// Handles the Friendly encounter, once per level.
/// The player sails into the trigger on Friendly, sees a random result,
/// and receives a saved coin reward exactly once.
/// Off by default: every encounter is a fight, run by CombatEncounter.
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
public sealed class EncounterShip : MonoBehaviour
{
    [Header("World")] [Tooltip("The Rigidbody2D belonging to the player ship.")] [SerializeField]
    private Rigidbody2D _playerBody;

    [Tooltip("Temporarily stop player sailing when the encounter starts.")] [SerializeField]
    private ShipMotor2D _shipMotor;

    [Tooltip("Runs Aggressive fights. The Friendly popup only opens while it is Idle.")] [SerializeField]
    private CombatEncounter _combat;

    [Header("UI — Existing Level Canvas")]
    [Tooltip("Popup containing TXT_Encounter and BTN_Interact.")]
    [SerializeField]
    private GameObject _encounterPanel;

    [Tooltip("Result popup (PNL_Result), shared with CombatEncounter.")] [SerializeField]
    private EncounterResultUI _resultUI;

    [Tooltip("On = the Friendly popup. Off (the default) = every encounter is a fight, run by CombatEncounter.")]
    [SerializeField]
    private bool _friendly;

    private bool _canInteract;
    private bool _resolved;

    /// <summary>True once the Friendly encounter has been resolved.</summary>
    public bool IsResolved => _resolved;

    [Header("HUD")] [SerializeField] private CoinCounter _coinCounter;

    /// <summary>Begin a fresh run with the encounter popup hidden.</summary>
    private void Start()
    {
        if (_encounterPanel != null) _encounterPanel.SetActive(false);
    }

    /// <summary>Offer an interaction when the player enters this world's trigger.</summary>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_playerBody == null || _resolved || _canInteract ||
            other.attachedRigidbody != _playerBody)
            return;

        // Fights are run by CombatEncounter, not by this popup.
        if (!_friendly || _combat.CurrentState != CombatEncounter.State.Idle) return;

        _canInteract = true;

        if (_shipMotor != null)
            _shipMotor.enabled = false;

        _playerBody.linearVelocity = Vector2.zero;
        _playerBody.angularVelocity = 0f;

        if (_encounterPanel != null)
            _encounterPanel.SetActive(true);
    }

    /// <summary>
    /// Resolves the Friendly encounter, saves the stage reward once,
    /// and displays the result.
    /// </summary>
    public void Interact()
    {
        if (!_canInteract || _resolved)
            return;

        if (Services.Config?.Economy == null ||
            _coinCounter == null ||
            _resultUI == null)
        {
            Debug.LogError(
                "EncounterShip: missing UI or economy services.",
                this);
            return;
        }

        EconomyConfig economy = Services.Config.Economy;

        // Prevent duplicate rewards.
        _resolved = true;

        // M4: Fixed Probability System, configurable through EconomyConfig.
        float winChance = economy.friendlyWinChance;

        bool won = winChance >= 1f ||
                   (winChance > 0f && Random.value < winChance);

        // Winning the encounter completes the stage. Befriending gives no plunder.
        int stageReward = won ? economy.coinsPerLevel : 0;

        _coinCounter.Add(stageReward);

        if (_encounterPanel != null)
            _encounterPanel.SetActive(false);

        _resultUI.Show("Friendly encounter", won, stageReward, 0);
    }
}
