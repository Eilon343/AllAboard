using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the Settings screen.
/// Displays player identity, authentication status
/// and application version using existing services.
/// </summary>
public sealed class SettingsScreenUI : MonoBehaviour
{
    #region Inspector References

    [Header("Account")]

    // Displays the unique player ID received from UGS.
    [SerializeField]
    private TMP_Text playerIdText;

    [SerializeField] private TMP_Text usernameText;

    // Displays the current authentication state.
    [SerializeField] private TMP_Text authStatusText;

    [Header("Account Actions")] [SerializeField]
    private Button createAccountButton;

    [SerializeField] private Button signInButton;

    [SerializeField] private TMP_Text createAccountButtonText;

    [SerializeField] private AccountScreenUI accountScreen;

    [SerializeField] private AccountTransition accountTransition;
    [Header("Developer Info")]

    // Container for development-only information.
    [SerializeField]
    private GameObject debugPanel;

    // Displays the installed application version.
    [SerializeField] private TMP_Text versionText;

    // Displays the configured UGS environment.
    [SerializeField] private TMP_Text environmentText;

    // Displays the active configuration source.
    [SerializeField] private TMP_Text configSourceText;

    // Displays the supported save schema version.
    [SerializeField] private TMP_Text saveSchemaText;

    #endregion

    #region Unity Lifecycle

    // Called every time the settings panel becomes active.
    // Refreshing here prevents displaying outdated information.
    private void OnEnable()
    {
        Refresh();
    }

    #endregion

    #region Navigation

    // Opens the settings panel.
    // SetActive(true) automatically triggers OnEnable().
    public void Open()
    {
        gameObject.SetActive(true);
    }

    // Closes the settings panel without reloading Home.
    public void Close()
    {
        gameObject.SetActive(false);
    }

    #endregion

    #region Player Information

    /// <summary>
    /// Reads current information from the existing services
    /// and updates the UI.
    /// </summary>
    public void Refresh()
    {
        // Show Guest if there is no info available
        if (usernameText != null)
        {
            var username = Services.Auth?.Username;

            usernameText.text =
                string.IsNullOrEmpty(username)
                    ? "Guest / Unknown"
                    : username;
        }

        // Authentication is initialized by Bootstrap.
        var auth = Services.Auth;

        // The null check also protects the UI when
        // running a scene without Bootstrap.
        bool signedIn = auth != null && auth.IsSignedIn;

        // Update the player ID.
        if (playerIdText != null)
        {
            playerIdText.text = signedIn
                ? auth.PlayerId
                : "Unavailable";
        }

        // Update authentication status.
        if (authStatusText != null)
        {
            authStatusText.text = signedIn
                ? "Signed in"
                : "Not signed in";

            authStatusText.color = signedIn
                ? new Color32(77, 135, 80, 255)
                : new Color32(180, 65, 65, 255);
        }

        // Developer information is visible only in
        // the Unity Editor and Development Builds.
        bool isDevelopment =
            Application.isEditor || Debug.isDebugBuild;

        if (debugPanel != null)
        {
            debugPanel.SetActive(isDevelopment);
        }

        // Read the real version from Unity Player Settings.
        if (versionText != null)
        {
            versionText.text =
                $"Version: {Application.version}";
        }

        // Display the environment configured for UGS.
        if (environmentText != null)
        {
            environmentText.text =
                $"Environment: {UgsAuthService.EnvironmentName}";
        }

        // Display the current configuration source.
        if (configSourceText != null)
        {
            string source = Services.Config?.Source ?? "Unavailable";

            configSourceText.text = $"Config: {source}";
        }

        // Display the supported save format version.
        if (saveSchemaText != null)
        {
            saveSchemaText.text =
                $"Save Schema: v{ProgressData.CurrentVersion}";
        }
        RefreshAccountActions();
    }

    /// <summary>
    /// Copies the current player ID to the device clipboard.
    /// </summary>
    public void CopyPlayerId()
    {
        var auth = Services.Auth;

        if (auth == null || !auth.IsSignedIn)
        {
            return;
        }

        GUIUtility.systemCopyBuffer = auth.PlayerId;
    }

    // The account button: Create Account for a guest, Log Out for a registered player.
    public async void OnAccountButton()
    {
        if (!AccountTransition.CanLogOut())
        {
            accountScreen.OpenCreateAccount();
            return;
        }

        createAccountButton.interactable = false;   // no second tap while logging out
        bool loggedOut = false;
        try
        {
            loggedOut = await accountTransition.LogOutAsync();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"Log out failed: {ex.GetType().Name}");
        }

        Refresh();
        if (!loggedOut && authStatusText != null)
            authStatusText.text = "Log out needs a connection.";
    }

    #endregion

    #region Account State

    /// <summary>
    /// Updates account actions based on the current identity.
    /// </summary>
    private void RefreshAccountActions()
    {
        var auth = Services.Auth;

        bool isSignedIn = auth != null && auth.IsSignedIn;

        bool isRegistered = isSignedIn &&
                            !string.IsNullOrEmpty(auth.Username);

        if (createAccountButtonText != null)
        {
            createAccountButtonText.text = isRegistered
                ? "LOG OUT"
                : "CREATE ACCOUNT";
        }

        if (signInButton != null)
        {
            signInButton.gameObject.SetActive(AccountTransition.CanSignIn());
        }

        // Create Account for a guest, Log Out for a registered player: both need a session.
        if (createAccountButton != null)
        {
            createAccountButton.interactable = isSignedIn;
        }

    }

    #endregion
}