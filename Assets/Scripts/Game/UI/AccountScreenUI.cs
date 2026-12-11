
using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the shared authentication panel.
/// Authentication operations are delegated to IAuthService.
/// </summary>
public sealed class AccountScreenUI : MonoBehaviour
{
    #region Inspector References

    [SerializeField] private AccountTransition accountTransition;

    [Header("Navigation")]
    [SerializeField] private SettingsScreenUI settingsScreen;

    [Header("Input Fields")]
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;

    [Header("Labels")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text errorText;
    [SerializeField] private TMP_Text submitText;
    [SerializeField] private TMP_Text showPasswordText;

    [Header("Buttons")]
    [SerializeField] private Button submitButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button cancelButton;

    #endregion

    #region State

    private bool createAccount;
    private bool passwordVisible;
    private bool isBusy;

    #endregion

    #region Navigation

    public void OpenCreateAccount()
    {
        OpenPanel(true);
    }

    public void OpenSignIn()
    {
        OpenPanel(false);
    }

    private void OpenPanel(bool isCreateAccount)
    {
        if (isBusy)
            return;

        createAccount = isCreateAccount;

        usernameInput.text = string.Empty;
        passwordInput.text = string.Empty;
        errorText.text = string.Empty;

        titleText.text = createAccount
            ? "CREATE ACCOUNT"
            : "SIGN IN";

        submitText.text = titleText.text;

        passwordVisible = false;
        RefreshPasswordVisibility();

        gameObject.SetActive(true);

        if (settingsScreen != null)
            settingsScreen.Close();
    }

    public void Close()
    {
        if (isBusy)
            return;

        passwordInput.text = string.Empty;
        errorText.text = string.Empty;

        gameObject.SetActive(false);

        if (settingsScreen != null)
            settingsScreen.Open();
    }

    #endregion

    #region Password Visibility

    public void TogglePasswordVisibility()
    {
        if (isBusy)
            return;

        passwordVisible = !passwordVisible;

        RefreshPasswordVisibility();
    }

    private void RefreshPasswordVisibility()
    {
        passwordInput.contentType = passwordVisible
            ? TMP_InputField.ContentType.Standard
            : TMP_InputField.ContentType.Password;

        passwordInput.lineType =
            TMP_InputField.LineType.SingleLine;

        passwordInput.ForceLabelUpdate();

        showPasswordText.text = passwordVisible
            ? "HIDE PW"
            : "SHOW PW";
    }

    #endregion

    #region Authentication

    // Entry point for the Submit button.
    public async void Submit()
    {
        if (isBusy)
            return;

        await SubmitAsync();
    }

    private async Task SubmitAsync()
    {
        string username = usernameInput.text.Trim();
        string password = passwordInput.text;

        errorText.text = string.Empty;

        if (username.Length < 3 || username.Length > 20)
        {
            errorText.text =
                "Username must contain 3-20 characters.";
            return;
        }

        if (password.Length < 8 || password.Length > 30)
        {
            errorText.text =
                "Password must contain 8-30 characters.";
            return;
        }

        if (Services.Auth == null)
        {
            errorText.text =
                "Authentication is unavailable.";
            return;
        }

        if (!createAccount && !AccountTransition.CanSignIn())
        {
            errorText.text = "Sign in is only available on a fresh install.";
            return;
        }

        SetBusy(true);

        bool success = false;

        try
        {
            if (createAccount)
                await Services.Auth.SignUpAsync(username, password);
            else
                await accountTransition.SignInAsync(username, password);

            success = true;
        }
        catch (Exception ex)
        {
            // Do not log credentials or raw request data.
            Debug.LogWarning(
                $"Authentication failed: {ex.GetType().Name}");

            errorText.text = createAccount
                ? "Account creation failed. Check your details or connection."
                : "Sign in failed. Check your details or connection.";
        }
        finally
        {
            passwordInput.text = string.Empty;
            SetBusy(false);
        }

        if (success)
        {
            Close();
        }
    }

    #endregion

    #region Loading State

    private void SetBusy(bool busy)
    {
        isBusy = busy;

        submitButton.interactable = !busy;
        closeButton.interactable = !busy;
        cancelButton.interactable = !busy;

        usernameInput.interactable = !busy;
        passwordInput.interactable = !busy;

        submitText.text = busy
            ? "PLEASE WAIT..."
            : createAccount
                ? "CREATE ACCOUNT"
                : "SIGN IN";
    }

    #endregion
}
