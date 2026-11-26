using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using IntelliVerseX.Core;
using IntelliVerseX.Auth;
using IntelliVerseX.Auth.Models;
using IntelliVerseX.Streak;
using IntelliVerseX.Streak.Models;
using IntelliVerseX.Economy;
using IntelliVerseX.Economy.Models;
using IntelliVerseX.Catalog;
using IntelliVerseX.Catalog.Models;
using IntelliVerseX.Time;
using IntelliVerseX.Time.Models;
using IntelliVerseX.Telemetry;
using IntelliVerseX.Telemetry.Models;

/// <summary>
/// IntelliVerseX SDK Test & Demonstration Controller.
/// Provides both uGUI Inspector bindings and an immediate tabbed OnGUI test dashboard
/// covering all 28 endpoints: Auth & Identity, Daily Streaks, Economy & Wallets,
/// Catalog, Server Clock Sync, and Telemetry / Analytics.
/// </summary>
public class GameStartup : MonoBehaviour
{
    public enum IVXGatewayTarget
    {
        RemoteStaging,   // sdk.intelli-verse-x.ai:3000
        LocalhostUSB,    // localhost:3000 (Android adb reverse, iOS Simulator)
        EmulatorLoopback // 10.0.2.2:3000 (Android Studio AVD)
    }

    [Header("SDK Connection Settings")]
    [SerializeField] private IVXGatewayTarget gatewayPreset = IVXGatewayTarget.RemoteStaging;
    [SerializeField] private string host = "sdk.intelli-verse-x.ai";
    [SerializeField] private int port = 3000;
    [SerializeField] private string apiKey = "pk_dev_test123";

    [Header("Optional uGUI Input Fields")]
    [SerializeField] private InputField inputName;
    [SerializeField] private InputField inputEmail;
    [SerializeField] private InputField inputPassword;
    [SerializeField] private InputField inputOtp;
    [SerializeField] private InputField inputResetToken;
    [SerializeField] private InputField inputNewPassword;

    [Header("Optional uGUI Buttons (Auth & Streak)")]
    [SerializeField] private Button btnGuestLogin;
    [SerializeField] private Button btnSignup;
    [SerializeField] private Button btnVerifyOtp;
    [SerializeField] private Button btnLogin;
    [SerializeField] private Button btnRestoreSession;
    [SerializeField] private Button btnClaimStreak;
    [SerializeField] private Button btnLinkEmail;
    [SerializeField] private Button btnVerifyLinkOtp;
    [SerializeField] private Button btnForgotPassword;
    [SerializeField] private Button btnVerifyResetOtp;
    [SerializeField] private Button btnResetPassword;
    [SerializeField] private Button btnDeleteAccount;
    [SerializeField] private Button btnSwitchGame;

    [Header("Optional uGUI Buttons (Economy, Catalog, Telemetry)")]
    [SerializeField] private Button btnClaimAction;
    [SerializeField] private Button btnTransact;
    [SerializeField] private Button btnGetBalance;
    [SerializeField] private Button btnGetLedger;
    [SerializeField] private Button btnGetCatalog;
    [SerializeField] private Button btnSyncTime;
    [SerializeField] private Button btnTrackCustomEvent;
    [SerializeField] private Button btnSendBeacon;
    [SerializeField] private Button btnTestCrash;
    [SerializeField] private Button btnForceFlushTelemetry;

    [Header("Optional uGUI Display Labels")]
    [SerializeField] private Text textStatus;
    [SerializeField] private Text textSession;
    [SerializeField] private Text textWallets;
    [SerializeField] private Text textLogs;

    [Header("Interactive GUI Overlay")]
    [SerializeField] private bool showOnGuiOverlay = true;

    // Subsystem Services (Accessed via IVXSDK unified entry)
    private IIVXAuthService _authService;
    private IIVXStreakService _streakService;
    private IIVXEconomyService _economyService;
    private IIVXCatalogService _catalogService;
    private IIVXTimeService _timeService;
    private IIVXTelemetryService _telemetryService;

    // Runtime Session State
    private string _activeSessionToken = "";
    private string _activeRefreshToken = "";
    private string _activePlayerId = "";
    private string _activeMasterUserId = "";
    private bool _isGuest = false;

    // Auth Form State
    private string _formName = "Alex Player";
    private string _formEmail = "alex.player@example.com";
    private string _formPassword = "supersecretpassword123";
    private string _formOtp = "";
    private string _formResetToken = "";
    private string _formNewPassword = "supersecretpassword1234";
    private string _formOAuthIdToken = "mock_oauth_identity_token";

    // Wallet & Economy State
    private string _primaryWalletName = "primary";
    private string _primaryBalance = "0";
    private string _secondaryWalletName = "secondary";
    private string _secondaryBalance = "0";
    private string _globalCurrency = "IVX_CREDITS";
    private string _globalBalance = "0";
    private string _formActionKey = "action_daily_checkin";
    private string _formTransactTier = "game";
    private string _formTransactOp = "CREDIT";
    private string _formTransactAmount = "100";
    private string _lastLedgerSummary = "No ledger entries queried yet.";

    // Catalog & Time State
    private string _lastCatalogSummary = "Catalog not fetched yet.";
    private int _catalogPage = 1;
    private int _catalogLimit = 10;
    private string _lastTimeSyncSummary = "Server time not synchronized yet.";

    // Telemetry State
    private string _customEventName = "level_complete";
    private string _customEventParam = "Level-01";

    // GUI Navigation & Log tracking
    private int _selectedTab = 0;
    private readonly string[] _tabNames = new string[] { "Identity", "Economy", "Streaks & Catalog", "Time & Telemetry", "Logs" };
    private readonly StringBuilder _logBuilder = new StringBuilder();
    private Vector2 _logScrollPos;
    private Vector2 _guiScrollPos;

    private void Awake()
    {
        // Apply Gateway Target Preset (Staging, Localhost USB, or Emulator)
        ApplyGatewayPreset();

        // Initialize SDK Connection & Subsystems
        IVXSDK.Init(host, port, apiKey);
        _authService = IVXSDK.Auth;
        _streakService = IVXSDK.Streak;
        _economyService = IVXSDK.Economy;
        _catalogService = IVXSDK.Catalog;
        _timeService = IVXSDK.Time;
        _telemetryService = IVXSDK.Telemetry;

        Log($"[Init] SDK Initialized to {host}:{port} with Key: {apiKey}");
        Log($"[Analytics] Tracker active. SessionId: {IVXSDK.Analytics.SessionId}, GuestUuid: {IVXSDK.Analytics.GuestUuid}");
    }

    private void Start()
    {
        // Sync default values to uGUI input fields and register change listeners
        if (inputName != null)
        {
            inputName.text = _formName;
            inputName.onValueChanged.AddListener(val => _formName = val);
        }
        if (inputEmail != null)
        {
            inputEmail.text = _formEmail;
            inputEmail.onValueChanged.AddListener(val => _formEmail = val);
        }
        if (inputPassword != null)
        {
            inputPassword.text = _formPassword;
            inputPassword.onValueChanged.AddListener(val => _formPassword = val);
        }
        if (inputOtp != null)
        {
            inputOtp.text = _formOtp;
            inputOtp.onValueChanged.AddListener(val => _formOtp = val);
        }
        if (inputResetToken != null)
        {
            inputResetToken.text = _formResetToken;
            inputResetToken.onValueChanged.AddListener(val => _formResetToken = val);
        }
        if (inputNewPassword != null)
        {
            inputNewPassword.text = _formNewPassword;
            inputNewPassword.onValueChanged.AddListener(val => _formNewPassword = val);
        }

        // Auto-wire uGUI Button Listeners (Auth)
        if (btnGuestLogin != null) btnGuestLogin.onClick.AddListener(OnBtnGuestLoginClicked);
        if (btnSignup != null) btnSignup.onClick.AddListener(OnBtnSignupClicked);
        if (btnVerifyOtp != null) btnVerifyOtp.onClick.AddListener(OnBtnVerifyOtpClicked);
        if (btnLogin != null) btnLogin.onClick.AddListener(OnBtnLoginClicked);
        if (btnRestoreSession != null) btnRestoreSession.onClick.AddListener(OnBtnRestoreSessionClicked);
        if (btnClaimStreak != null) btnClaimStreak.onClick.AddListener(OnBtnClaimStreakClicked);
        if (btnLinkEmail != null) btnLinkEmail.onClick.AddListener(OnBtnLinkEmailClicked);
        if (btnVerifyLinkOtp != null) btnVerifyLinkOtp.onClick.AddListener(OnBtnVerifyLinkOtpClicked);
        if (btnForgotPassword != null) btnForgotPassword.onClick.AddListener(OnBtnForgotPasswordClicked);
        if (btnVerifyResetOtp != null) btnVerifyResetOtp.onClick.AddListener(OnBtnVerifyResetOtpClicked);
        if (btnResetPassword != null) btnResetPassword.onClick.AddListener(OnBtnResetPasswordClicked);
        if (btnDeleteAccount != null) btnDeleteAccount.onClick.AddListener(OnBtnDeleteAccountClicked);
        if (btnSwitchGame != null) btnSwitchGame.onClick.AddListener(OnBtnSwitchGameClicked);

        // Auto-wire uGUI Button Listeners (Economy, Catalog, Time, Telemetry)
        if (btnClaimAction != null) btnClaimAction.onClick.AddListener(OnBtnClaimActionClicked);
        if (btnTransact != null) btnTransact.onClick.AddListener(OnBtnTransactClicked);
        if (btnGetBalance != null) btnGetBalance.onClick.AddListener(OnBtnGetBalanceClicked);
        if (btnGetLedger != null) btnGetLedger.onClick.AddListener(OnBtnGetLedgerClicked);
        if (btnGetCatalog != null) btnGetCatalog.onClick.AddListener(OnBtnGetCatalogClicked);
        if (btnSyncTime != null) btnSyncTime.onClick.AddListener(OnBtnSyncTimeClicked);
        if (btnTrackCustomEvent != null) btnTrackCustomEvent.onClick.AddListener(OnBtnTrackCustomEventClicked);
        if (btnSendBeacon != null) btnSendBeacon.onClick.AddListener(OnBtnSendBeaconClicked);
        if (btnTestCrash != null) btnTestCrash.onClick.AddListener(OnBtnTestCrashReportClicked);
        if (btnForceFlushTelemetry != null) btnForceFlushTelemetry.onClick.AddListener(OnBtnForceFlushTelemetryClicked);

        UpdateStatusLabels("Ready. Select an action or use the interactive OnGUI overlay.");
    }

    #region 1. Auth & Identity Handlers

    public async void OnBtnGuestLoginClicked()
    {
        try
        {
            UpdateStatusLabels("Creating guest session...");
            string uuid = SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrEmpty(uuid) || uuid == SystemInfo.unsupportedIdentifier)
            {
                uuid = "unity-device-" + Guid.NewGuid().ToString().Substring(0, 8);
            }

            Log($"Logging in as guest (UUID: {uuid})...");
            var res = await _authService.LoginAsGuestAsync(uuid);

            _activeSessionToken = res.session_token ?? "";
            _activeRefreshToken = res.refresh_token ?? "";
            _activePlayerId = res.player_id ?? (res.player != null ? res.player.id : "");
            _activeMasterUserId = res.player != null ? res.player.master_user_id : "";
            _isGuest = true;

            // Zero-Trust Analytics Identity Registration
            IVXSDK.Analytics.SetAuthenticatedSessionToken(_activeSessionToken);
            IVXSDK.Analytics.SetUserIdentified("guest", isGuest: true);

            ApplyWallets(res.global_wallet, res.game_wallets);
            Log($"[PASS] Guest session active! PlayerId: {_activePlayerId}");
            UpdateStatusLabels($"Guest logged in: {_activePlayerId}");
        }
        catch (Exception ex)
        {
            HandleException("Guest Login", ex);
        }
    }

    public async void OnBtnSignupClicked()
    {
        try
        {
            SyncInputsFromUGUI();
            UpdateStatusLabels("Submitting signup request...");
            Log($"Signing up: Name='{_formName}', Email='{_formEmail}'...");

            var res = await _authService.SignupAsync(_formName, _formEmail, _formPassword);
            Log($"[PASS] Signup OTP dispatched! Status: {res.status}, Expires in: {res.expires_in_seconds}s");
            UpdateStatusLabels($"Signup OTP sent to {_formEmail}");
        }
        catch (Exception ex)
        {
            HandleException("Signup", ex);
        }
    }

    public async void OnBtnVerifyOtpClicked()
    {
        try
        {
            SyncInputsFromUGUI();
            if (string.IsNullOrEmpty(_formOtp))
            {
                Log("[WARN] Please enter the 6-digit OTP code.");
                return;
            }

            UpdateStatusLabels("Verifying OTP code...");
            Log($"Verifying signup OTP '{_formOtp}' for {_formEmail}...");

            var res = await _authService.VerifyOtpAsync(_formEmail, _formOtp);
            _activeSessionToken = res.session_token ?? "";
            _activeRefreshToken = res.refresh_token ?? "";
            _activePlayerId = res.player != null ? res.player.id : "";
            _activeMasterUserId = res.player != null ? res.player.master_user_id : "";
            _isGuest = res.player != null && res.player.is_guest;

            // Zero-Trust Analytics Identity Registration
            IVXSDK.Analytics.SetAuthenticatedSessionToken(_activeSessionToken);
            IVXSDK.Analytics.SetUserIdentified("email_password", isGuest: false);

            ApplyWallets(res.global_wallet, res.game_wallets);
            Log($"[PASS] OTP Verified! Account active. SessionToken: {_activeSessionToken.Substring(0, Mathf.Min(12, _activeSessionToken.Length))}...");
            UpdateStatusLabels($"Account verified: {_formEmail}");
        }
        catch (Exception ex)
        {
            HandleException("Verify OTP", ex);
        }
    }

    public async void OnBtnLoginClicked()
    {
        try
        {
            SyncInputsFromUGUI();
            UpdateStatusLabels("Authenticating email & password...");
            Log($"Logging in: {_formEmail}...");

            var res = await _authService.LoginAsync(_formEmail, _formPassword);
            _activeSessionToken = res.session_token ?? "";
            _activeRefreshToken = res.refresh_token ?? "";
            _activePlayerId = res.player != null ? res.player.id : "";
            _activeMasterUserId = res.player != null ? res.player.master_user_id : "";
            _isGuest = res.player != null && res.player.is_guest;

            // Zero-Trust Analytics Identity Registration
            IVXSDK.Analytics.SetAuthenticatedSessionToken(_activeSessionToken);
            IVXSDK.Analytics.SetUserIdentified("email_password", isGuest: false);

            ApplyWallets(res.global_wallet, res.game_wallets);
            Log($"[PASS] Login successful! MasterUserId: {_activeMasterUserId}");
            UpdateStatusLabels($"Logged in as {_formEmail}");
        }
        catch (Exception ex)
        {
            HandleException("Login", ex);
        }
    }

    public async void OnBtnRestoreSessionClicked()
    {
        try
        {
            if (string.IsNullOrEmpty(_activeRefreshToken))
            {
                Log("[WARN] No refresh token available. Please login or verify OTP first.");
                return;
            }

            UpdateStatusLabels("Restoring session via refresh token...");
            Log("Restoring session (cold-boot token rotation)...");

            var res = await _authService.RestoreSessionAsync(_activeRefreshToken);
            _activeSessionToken = res.session_token ?? "";
            _activeRefreshToken = res.refresh_token ?? "";
            _activePlayerId = res.player != null ? res.player.id : "";
            _activeMasterUserId = res.player != null ? res.player.master_user_id : "";
            _isGuest = res.player != null && res.player.is_guest;

            // Zero-Trust Analytics Identity Registration
            IVXSDK.Analytics.SetAuthenticatedSessionToken(_activeSessionToken);
            IVXSDK.Analytics.SetUserIdentified(_isGuest ? "guest" : "email_password", _isGuest);

            ApplyWallets(res.global_wallet, res.game_wallets);
            Log($"[PASS] Session restored! Rotated RefreshToken: {_activeRefreshToken.Substring(0, Mathf.Min(10, _activeRefreshToken.Length))}...");
            UpdateStatusLabels("Session successfully restored & rotated.");
        }
        catch (Exception ex)
        {
            HandleException("Session Restore", ex);
        }
    }

    public async void OnBtnRequestMagicOtpClicked()
    {
        try
        {
            SyncInputsFromUGUI();
            UpdateStatusLabels("Requesting Magic Login OTP...");
            Log($"Magic Login OTP requested for: {_formEmail}...");

            var res = await _authService.RequestMagicLoginOtpAsync(_formEmail);
            Log($"[PASS] Magic Login OTP dispatched! Status: {res.status}, Expires in: {res.expires_in_seconds}s");
            UpdateStatusLabels($"Magic OTP sent to {_formEmail}");
        }
        catch (Exception ex)
        {
            HandleException("Magic OTP Request", ex);
        }
    }

    public async void OnBtnVerifyMagicOtpClicked()
    {
        try
        {
            SyncInputsFromUGUI();
            if (string.IsNullOrEmpty(_formOtp))
            {
                Log("[WARN] Enter the 6-digit Magic Login OTP.");
                return;
            }

            UpdateStatusLabels("Verifying Magic Login OTP...");
            Log($"Verifying Magic OTP '{_formOtp}' for {_formEmail}...");

            var res = await _authService.VerifyMagicLoginOtpAsync(_formEmail, _formOtp);
            _activeSessionToken = res.session_token ?? "";
            _activeRefreshToken = res.refresh_token ?? "";
            _activePlayerId = res.player != null ? res.player.id : "";
            _activeMasterUserId = res.player != null ? res.player.master_user_id : "";
            _isGuest = res.player != null && res.player.is_guest;

            IVXSDK.Analytics.SetAuthenticatedSessionToken(_activeSessionToken);
            IVXSDK.Analytics.SetUserIdentified("magic_link", isGuest: false);

            ApplyWallets(res.global_wallet, res.game_wallets);
            Log($"[PASS] Magic Login successful! Session token acquired.");
            UpdateStatusLabels($"Magic Login verified for {_formEmail}");
        }
        catch (Exception ex)
        {
            HandleException("Magic OTP Verify", ex);
        }
    }

    public async void OnBtnLinkEmailClicked()
    {
        try
        {
            if (string.IsNullOrEmpty(_activeSessionToken))
            {
                Log("[WARN] Must be logged into a guest session to initiate account linking.");
                return;
            }

            SyncInputsFromUGUI();
            UpdateStatusLabels("Initiating guest account conversion...");
            Log($"Linking guest character to email: {_formEmail}...");

            var res = await _authService.LinkGuestToEmailAsync(_activeSessionToken, _formEmail, _formPassword, _formName);
            Log($"[PASS] Linking OTP sent! Status: {res.status}, Expires in: {res.expires_in_seconds}s");
            UpdateStatusLabels($"Linking OTP sent to {_formEmail}");
        }
        catch (Exception ex)
        {
            HandleException("Link Email", ex);
        }
    }

    public async void OnBtnVerifyLinkOtpClicked()
    {
        try
        {
            if (string.IsNullOrEmpty(_activeSessionToken))
            {
                Log("[WARN] Must have an active guest session to verify linking OTP.");
                return;
            }

            SyncInputsFromUGUI();
            if (string.IsNullOrEmpty(_formOtp))
            {
                Log("[WARN] Enter the 6-digit Linking OTP received via email.");
                return;
            }

            UpdateStatusLabels("Verifying linking OTP & finalizing conversion...");
            Log($"Verifying linking OTP '{_formOtp}'...");

            var res = await _authService.VerifyGuestLinkingOtpAsync(_activeSessionToken, _formOtp);
            _activeSessionToken = res.session_token ?? _activeSessionToken;
            _activeRefreshToken = res.refresh_token ?? _activeRefreshToken;
            _activePlayerId = res.player != null ? res.player.id : _activePlayerId;
            _activeMasterUserId = res.player != null ? res.player.master_user_id : _activeMasterUserId;
            _isGuest = res.player != null && res.player.is_guest;

            IVXSDK.Analytics.SetAuthenticatedSessionToken(_activeSessionToken);
            IVXSDK.Analytics.SetUserIdentified("email_conversion", isGuest: false);

            ApplyWallets(res.global_wallet, res.game_wallets);
            Log($"[PASS] Account Successfully Converted! Master User ID: {_activeMasterUserId}");
            UpdateStatusLabels("Guest account permanently linked!");
        }
        catch (Exception ex)
        {
            HandleException("Verify Link OTP", ex);
        }
    }

    public async void OnBtnForgotPasswordClicked()
    {
        try
        {
            SyncInputsFromUGUI();
            UpdateStatusLabels("Requesting password reset OTP...");
            Log($"Forgot Password request for: {_formEmail}...");

            var res = await _authService.ForgotPasswordAsync(_formEmail);
            Log($"[PASS] Password Reset Request: {res.status}. Message: {res.message}");
            UpdateStatusLabels("Password reset code dispatched.");
        }
        catch (Exception ex)
        {
            HandleException("Forgot Password", ex);
        }
    }

    public async void OnBtnVerifyResetOtpClicked()
    {
        try
        {
            SyncInputsFromUGUI();
            if (string.IsNullOrEmpty(_formOtp))
            {
                Log("[WARN] Enter the 6-digit password reset OTP.");
                return;
            }

            UpdateStatusLabels("Verifying reset OTP...");
            Log($"Verifying reset OTP '{_formOtp}' for {_formEmail}...");

            var res = await _authService.VerifyResetOtpAsync(_formEmail, _formOtp);
            _formResetToken = res.reset_token ?? "";
            if (inputResetToken != null) inputResetToken.text = _formResetToken;

            Log($"[PASS] Reset OTP verified! Received Reset Token: {_formResetToken.Substring(0, Mathf.Min(12, _formResetToken.Length))}...");
            UpdateStatusLabels("Reset token acquired. Ready to set new password.");
        }
        catch (Exception ex)
        {
            HandleException("Verify Reset OTP", ex);
        }
    }

    public async void OnBtnResetPasswordClicked()
    {
        try
        {
            SyncInputsFromUGUI();
            if (string.IsNullOrEmpty(_formResetToken))
            {
                Log("[WARN] Reset Token is required to set new password.");
                return;
            }

            if (string.IsNullOrEmpty(_formNewPassword))
            {
                Log("[WARN] New Password cannot be empty.");
                return;
            }

            UpdateStatusLabels("Setting new password...");
            Log($"Resetting password with token: {_formResetToken.Substring(0, Mathf.Min(8, _formResetToken.Length))}...");

            var res = await _authService.ResetPasswordAsync(_formResetToken, _formNewPassword);
            _formPassword = _formNewPassword;
            if (inputPassword != null) inputPassword.text = _formPassword;

            Log($"[PASS] Password Reset Successful! {res.message}");
            UpdateStatusLabels("Password reset complete. You can now login with new password.");
        }
        catch (Exception ex)
        {
            HandleException("Reset Password", ex);
        }
    }

    public async void OnBtnDeleteAccountClicked()
    {
        try
        {
            SyncInputsFromUGUI();
            UpdateStatusLabels("Deleting player game profile...");
            Log($"Deleting profile for: {_formEmail}...");

            var res = await _authService.DeleteAccountAsync(_formEmail, _formPassword);
            _activeSessionToken = "";
            _activeRefreshToken = "";
            _activePlayerId = "";
            _activeMasterUserId = "";
            _primaryBalance = "0";

            IVXSDK.Analytics.SetAuthenticatedSessionToken(null);
            Log($"[PASS] Account Profile Deleted: {res.status} - {res.message}");
            UpdateStatusLabels("Account profile permanently deleted.");
        }
        catch (Exception ex)
        {
            HandleException("Delete Account", ex);
        }
    }

    public async void OnBtnGoogleOAuthClicked()
    {
        try
        {
            UpdateStatusLabels("Authenticating via Google OAuth ID token...");
            Log("Submitting Google OAuth token...");
            var res = await _authService.LoginViaGoogleAsync(_formOAuthIdToken);

            _activeSessionToken = res.session_token ?? "";
            _activeRefreshToken = res.refresh_token ?? "";
            _activePlayerId = res.player != null ? res.player.id : "";
            _activeMasterUserId = res.player != null ? res.player.master_user_id : "";
            _isGuest = false;

            IVXSDK.Analytics.SetAuthenticatedSessionToken(_activeSessionToken);
            IVXSDK.Analytics.SetUserIdentified("oauth_google", isGuest: false);

            ApplyWallets(res.global_wallet, res.game_wallets);
            Log($"[PASS] Google OAuth Login successful! Player: {_activePlayerId}");
            UpdateStatusLabels($"Google OAuth login verified.");
        }
        catch (Exception ex)
        {
            HandleException("Google OAuth", ex);
        }
    }

    public async void OnBtnAppleOAuthClicked()
    {
        try
        {
            UpdateStatusLabels("Authenticating via Apple OAuth Identity token...");
            Log("Submitting Apple OAuth token...");
            var res = await _authService.LoginViaAppleAsync(_formOAuthIdToken);

            _activeSessionToken = res.session_token ?? "";
            _activeRefreshToken = res.refresh_token ?? "";
            _activePlayerId = res.player != null ? res.player.id : "";
            _activeMasterUserId = res.player != null ? res.player.master_user_id : "";
            _isGuest = false;

            IVXSDK.Analytics.SetAuthenticatedSessionToken(_activeSessionToken);
            IVXSDK.Analytics.SetUserIdentified("oauth_apple", isGuest: false);

            ApplyWallets(res.global_wallet, res.game_wallets);
            Log($"[PASS] Apple OAuth Login successful! Player: {_activePlayerId}");
            UpdateStatusLabels($"Apple OAuth login verified.");
        }
        catch (Exception ex)
        {
            HandleException("Apple OAuth", ex);
        }
    }

    #endregion

    #region 2. Daily Streaks Handlers

    public async void OnBtnClaimStreakClicked()
    {
        try
        {
            if (string.IsNullOrEmpty(_activeSessionToken))
            {
                Log("[WARN] You must have an active session token to claim streaks.");
                return;
            }

            UpdateStatusLabels("Claiming server-authoritative streak reward...");
            Log("Submitting Daily Streak Claim request...");

            var res = await _streakService.ClaimDailyStreakAsync(_activeSessionToken);
            string rewardDesc = res.granted_reward != null 
                ? $"{res.granted_reward.amount} {res.granted_reward.currency} ({res.granted_reward.tier})" 
                : "Coins";

            _primaryBalance = res.revised_balance ?? _primaryBalance;
            Log($"[PASS] Streak Claimed! Day #{res.current_day_index}, Reward: {rewardDesc}, New Balance: {res.revised_balance}");
            UpdateStatusLabels($"Streak Day #{res.current_day_index} claimed! Balance: {res.revised_balance}");
        }
        catch (Exception ex)
        {
            HandleException("Streak Claim", ex);
        }
    }

    #endregion

    #region 3. Economy & Wallets Handlers

    public async void OnBtnClaimActionClicked()
    {
        try
        {
            if (string.IsNullOrEmpty(_activeSessionToken))
            {
                Log("[WARN] Session token is required to claim economy action.");
                return;
            }

            UpdateStatusLabels($"Claiming economy action '{_formActionKey}'...");
            Log($"Claiming action: '{_formActionKey}'...");

            var res = await _economyService.ClaimActionAsync(_formActionKey, _activeSessionToken);
            _primaryBalance = res.revised_balance ?? _primaryBalance;

            Log($"[PASS] Action Claimed! Key: {res.action_key}, Granted: {res.amount_granted} {res.currency_name}, New Balance: {res.revised_balance} (Tx: {res.transaction_id})");
            UpdateStatusLabels($"Action '{res.action_key}' claimed! +{res.amount_granted}");
        }
        catch (Exception ex)
        {
            HandleException("Claim Action", ex);
        }
    }

    public async void OnBtnTransactClicked()
    {
        try
        {
            if (string.IsNullOrEmpty(_activeSessionToken))
            {
                Log("[WARN] Session token is required to perform currency transaction.");
                return;
            }

            long amount = long.Parse(_formTransactAmount, CultureInfo.InvariantCulture);
            UpdateStatusLabels($"Executing {_formTransactOp} of {amount} ({_formTransactTier})...");
            Log($"Transacting: Op={_formTransactOp}, Amount={amount}, Tier={_formTransactTier}...");

            var res = await _economyService.TransactAsync(_formTransactTier, _formTransactOp, amount, _activeSessionToken);
            if (_formTransactTier == "global")
            {
                _globalBalance = res.revised_balance ?? _globalBalance;
            }
            else
            {
                _primaryBalance = res.revised_balance ?? _primaryBalance;
            }

            Log($"[PASS] Transact Success! Op: {res.operation}, Amount: {res.amount}, Revised: {res.revised_balance} (Tx: {res.transaction_id})");
            UpdateStatusLabels($"Transaction complete: {res.operation} {res.amount} -> {res.revised_balance}");
        }
        catch (Exception ex)
        {
            HandleException("Transact", ex);
        }
    }

    public async void OnBtnGetBalanceClicked()
    {
        try
        {
            if (string.IsNullOrEmpty(_activeSessionToken))
            {
                Log("[WARN] Session token is required to fetch currency balances.");
                return;
            }

            UpdateStatusLabels("Fetching authoritative wallet balances...");
            Log("Querying currency balances...");

            var res = await _economyService.GetBalanceAsync(_activeSessionToken);
            ApplyWallets(res.global_wallet, res.game_wallets);

            Log($"[PASS] Balances retrieved: Primary={_primaryBalance}, Secondary={_secondaryBalance}, Global={_globalBalance}");
            UpdateStatusLabels("Balances updated from server.");
        }
        catch (Exception ex)
        {
            HandleException("Get Balance", ex);
        }
    }

    public async void OnBtnGetLedgerClicked()
    {
        try
        {
            if (string.IsNullOrEmpty(_activeSessionToken))
            {
                Log("[WARN] Session token is required to fetch transaction ledger.");
                return;
            }

            UpdateStatusLabels("Fetching transaction ledger history...");
            Log("Querying ledger history (limit: 5)...");

            var res = await _economyService.GetLedgerAsync(_activeSessionToken, page: 1, limit: 5);
            var sb = new StringBuilder();
            if (res.items != null && res.items.Length > 0)
            {
                sb.AppendLine($"Recent Transactions ({res.items.Length} entries):");
                foreach (var item in res.items)
                {
                    sb.AppendLine($"• [{item.operation}] {item.amount} ({item.tier}) | Before: {item.balance_before} -> After: {item.balance_after} | Action: {item.action_key ?? "N/A"}");
                }
            }
            else
            {
                sb.AppendLine("Ledger is empty (0 transactions recorded).");
            }

            _lastLedgerSummary = sb.ToString();
            Log($"[PASS] Ledger retrieved: {res.items?.Length ?? 0} transactions.");
            UpdateStatusLabels($"Ledger retrieved ({res.items?.Length ?? 0} entries)");
        }
        catch (Exception ex)
        {
            HandleException("Get Ledger", ex);
        }
    }

    #endregion

    #region 4. Catalog & Time Handlers

    public async void OnBtnGetCatalogClicked()
    {
        try
        {
            UpdateStatusLabels("Fetching ecosystem game catalog...");
            Log($"Querying catalog (page: {_catalogPage}, limit: {_catalogLimit})...");

            var res = await _catalogService.GetCatalogAsync(_catalogPage, _catalogLimit);
            var sb = new StringBuilder();
            if (res.items != null && res.items.Length > 0)
            {
                sb.AppendLine($"Catalog Titles ({res.items.Length} returned):");
                foreach (var item in res.items)
                {
                    sb.AppendLine($"• {item.title_display_name} ({item.title_identifier}) - Apple: {item.apple_platform_available}, Google: {item.google_platform_available}");
                }
            }
            else
            {
                sb.AppendLine("No catalog items returned for this page.");
            }

            _lastCatalogSummary = sb.ToString();
            Log($"[PASS] Catalog retrieved! Found {res.items?.Length ?? 0} items.");
            UpdateStatusLabels($"Catalog loaded ({res.items?.Length ?? 0} items)");
        }
        catch (Exception ex)
        {
            HandleException("Get Catalog", ex);
        }
    }

    public async void OnBtnSyncTimeClicked()
    {
        try
        {
            UpdateStatusLabels("Synchronizing clock with server...");
            float clientStart = UnityEngine.Time.realtimeSinceStartup;

            var res = await _timeService.SyncTimeAsync();
            float roundTripLatency = (UnityEngine.Time.realtimeSinceStartup - clientStart) * 1000f;

            var serverDate = DateTimeOffset.FromUnixTimeMilliseconds((long)res.server_epoch_ms).ToLocalTime();
            _lastTimeSyncSummary = $"Server Time: {serverDate:yyyy-MM-dd HH:mm:ss.fff}\nEpoch ms: {res.server_epoch_ms:F0} | Cycle Conclusion: {res.cycle_conclusion_ms:F0} ms\nRound-trip Latency: {roundTripLatency:F1} ms";

            Log($"[PASS] Clock synced! Server Epoch: {res.server_epoch_ms:F0} ms, Latency: {roundTripLatency:F1} ms");
            UpdateStatusLabels($"Time synced (Latency: {roundTripLatency:F0} ms)");
        }
        catch (Exception ex)
        {
            HandleException("Time Sync", ex);
        }
    }

    #endregion

    #region 5. Telemetry & Analytics Handlers

    public void OnBtnTrackCustomEventClicked()
    {
        try
        {
            Log($"[Analytics] Emitting custom event '{_customEventName}'...");
            IVXSDK.Analytics.TrackCustomEvent(_customEventName, new Dictionary<string, object>
            {
                { "level_id", _customEventParam },
                { "player_score", 1250 },
                { "stars_earned", 3 }
            }, immediateFlush: false);

            Log($"[PASS] Event '{_customEventName}' queued in local analytics buffer.");
            UpdateStatusLabels($"Event '{_customEventName}' queued.");
        }
        catch (Exception ex)
        {
            HandleException("Track Custom Event", ex);
        }
    }

    public async void OnBtnSendBeaconClicked()
    {
        try
        {
            UpdateStatusLabels("Transmitting quit beacon...");
            Log("Sending telemetry beacon 'app_close'...");

            string sessionUuid = IVXSDK.Analytics.SessionId ?? Guid.NewGuid().ToString();
            var res = await _telemetryService.SendBeaconAsync("app_close", sessionUuid, 42.5);

            Log($"[PASS] Beacon transmitted! Status: {res.status}, Session: {sessionUuid}");
            UpdateStatusLabels("Exit beacon sent successfully.");
        }
        catch (Exception ex)
        {
            HandleException("Send Beacon", ex);
        }
    }

    public void OnBtnForceFlushTelemetryClicked()
    {
        try
        {
            Log("[Analytics] Forcing dispatch of all queued analytics batches...");
            IVXSDK.Analytics.FlushQueue();
            Log("[PASS] Analytics queue flushed.");
            UpdateStatusLabels("Analytics queue flushed.");
        }
        catch (Exception ex)
        {
            HandleException("Flush Telemetry", ex);
        }
    }

    public void OnBtnTestCrashReportClicked()
    {
        try
        {
            Log("[Telemetry] Simulating crash/exception reporting to backend...");
            try
            {
                // Artificially trigger an exception to test exception capture
                throw new InvalidOperationException("Simulated diagnostic crash from GameStartup UI button.");
            }
            catch (Exception testEx)
            {
                IVXSDK.Analytics.ReportException(testEx, new Dictionary<string, object>
                {
                    { "manual_trigger", true },
                    { "active_tab", _tabNames[_selectedTab] }
                });
            }

            Log("[PASS] Exception captured and forwarded to crash telemetry service (endpoint guard tested).");
            UpdateStatusLabels("Crash exception forwarded.");
        }
        catch (Exception ex)
        {
            HandleException("Crash Report", ex);
        }
    }

    public void OnBtnSwitchGameClicked()
    {
        apiKey = (apiKey == "pk_dev_test123") ? "pk_dev_test456" : "pk_dev_test123";
        IVXSDK.Init(host, port, apiKey);

        string gameTitle = (apiKey == "pk_dev_test123") ? "Game 1: Cyber Odyssey (Demo Studio)" : "Game 2: Neon Racer (Apex Studio)";
        Log($"[Switch Game] Reconfigured SDK to: {gameTitle} (API Key: {apiKey})");
        UpdateStatusLabels($"Switched to {gameTitle}");
    }

    public void SetGatewayTarget(IVXGatewayTarget target)
    {
        gatewayPreset = target;
        ApplyGatewayPreset();
        IVXSDK.Init(host, port, apiKey);
        Log($"[Gateway] Reconfigured SDK gateway to {target}: {host}:{port}");
        UpdateStatusLabels($"Gateway: {host}:{port}");
    }

    private void ApplyGatewayPreset()
    {
        switch (gatewayPreset)
        {
            case IVXGatewayTarget.RemoteStaging:
                host = "sdk.intelli-verse-x.ai";
                port = 3000;
                break;
            case IVXGatewayTarget.LocalhostUSB:
                host = "localhost";
                port = 3000;
                break;
            case IVXGatewayTarget.EmulatorLoopback:
                host = "10.0.2.2";
                port = 3000;
                break;
        }
    }

    #endregion

    #region Helpers & State Synchronization

    private void SyncInputsFromUGUI()
    {
        if (inputName != null) _formName = inputName.text;
        if (inputEmail != null) _formEmail = inputEmail.text;
        if (inputPassword != null) _formPassword = inputPassword.text;
        if (inputOtp != null) _formOtp = inputOtp.text;
        if (inputResetToken != null) _formResetToken = inputResetToken.text;
        if (inputNewPassword != null) _formNewPassword = inputNewPassword.text;
    }

    private void ApplyWallets(GlobalWallet globalWallet, GameWallets gameWallets)
    {
        if (globalWallet != null)
        {
            _globalCurrency = globalWallet.currency ?? "IVX_CREDITS";
            _globalBalance = globalWallet.balance ?? "0";
        }

        if (gameWallets != null)
        {
            if (gameWallets.primary != null)
            {
                _primaryWalletName = gameWallets.primary.name ?? "primary";
                _primaryBalance = gameWallets.primary.balance ?? "0";
            }
            if (gameWallets.secondary != null)
            {
                _secondaryWalletName = gameWallets.secondary.name ?? "secondary";
                _secondaryBalance = gameWallets.secondary.balance ?? "0";
            }
        }

        if (textWallets != null)
        {
            textWallets.text = $"Game: {_primaryWalletName}={_primaryBalance}, {_secondaryWalletName}={_secondaryBalance} | Global: {_globalCurrency}={_globalBalance}";
        }
    }

    private void UpdateStatusLabels(string status)
    {
        if (textStatus != null) textStatus.text = status;
        if (textSession != null)
        {
            string sessionSummary = string.IsNullOrEmpty(_activeSessionToken)
                ? "No active session"
                : $"Player: {_activePlayerId.Substring(0, Mathf.Min(8, _activePlayerId.Length))}... (is_guest: {_isGuest})";
            textSession.text = sessionSummary;
        }
    }

    private void HandleException(string context, Exception ex)
    {
        string errMsg = ex.Message;
        Log($"[FAIL] {context} Error: {errMsg}");
        UpdateStatusLabels($"Error in {context}: {errMsg}");
        Debug.LogError($"[GameStartup] {context} Exception: {ex}");
    }

    private void Log(string msg)
    {
        string entry = $"[{DateTime.Now:HH:mm:ss}] {msg}";
        Debug.Log(entry);
        _logBuilder.AppendLine(entry);

        if (textLogs != null)
        {
            textLogs.text = _logBuilder.ToString();
        }
    }

    #endregion

    #region Immediate Mode OnGUI Interactive Dashboard

    private void OnGUI()
    {
        if (!showOnGuiOverlay) return;

        // 1. Scale UI proportionally for high-DPI mobile screens (base reference: 480px width)
        float scale = Mathf.Max(1f, Screen.width / 480f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        GUI.skin.box.fontSize = 12;
        GUI.skin.button.fontSize = 12;
        GUI.skin.label.fontSize = 12;
        GUI.skin.textField.fontSize = 12;

        // 2. Use Screen.safeArea to respect notches/status bars while filling the full screen
        Rect safe = Screen.safeArea;
        float scaledX = safe.x / scale;
        // Convert Screen.safeArea (bottom-left origin) to GUI coordinates (top-left origin)
        float scaledY = (Screen.height - (safe.y + safe.height)) / scale;
        float scaledWidth = safe.width / scale;
        float scaledHeight = safe.height / scale;

        GUILayout.BeginArea(new Rect(scaledX, scaledY, scaledWidth, scaledHeight), "IntelliVerseX Multi-Subsystem Dashboard", GUI.skin.window);
        _guiScrollPos = GUILayout.BeginScrollView(_guiScrollPos);

        // Header / Tenant & Gateway Switcher
        GUILayout.BeginHorizontal();
        string currentTenant = (apiKey == "pk_dev_test123") ? "Game 1 (pk_dev_test123)" : "Game 2 (pk_dev_test456)";
        GUILayout.Label($"<b>Tenant:</b> {currentTenant}", GUILayout.Width(260));
        if (GUILayout.Button("Switch Tenant Key", GUILayout.Height(28)))
        {
            OnBtnSwitchGameClicked();
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label($"<b>Gateway:</b> {host}:{port}", GUILayout.Width(220));
        if (GUILayout.Button("Staging", GUILayout.Height(28), GUILayout.Width(75)))
        {
            SetGatewayTarget(IVXGatewayTarget.RemoteStaging);
        }
        if (GUILayout.Button("USB Local", GUILayout.Height(28), GUILayout.Width(85)))
        {
            SetGatewayTarget(IVXGatewayTarget.LocalhostUSB);
        }
        if (GUILayout.Button("Emulator", GUILayout.Height(28), GUILayout.Width(75)))
        {
            SetGatewayTarget(IVXGatewayTarget.EmulatorLoopback);
        }
        GUILayout.EndHorizontal();

        // Session & Balance Summary Badge
        GUILayout.BeginVertical(GUI.skin.box);
        string sessionBadge = string.IsNullOrEmpty(_activeSessionToken) 
            ? "<color=orange>Unauthenticated (Guest Telemetry Active)</color>" 
            : $"<color=green>Active Session ({(_isGuest ? "Guest" : "Registered")})</color>";
        GUILayout.Label($"<b>Status:</b> {sessionBadge}");
        GUILayout.Label($"Player ID: {(string.IsNullOrEmpty(_activePlayerId) ? "N/A" : _activePlayerId)} | Master User ID: {(string.IsNullOrEmpty(_activeMasterUserId) ? "N/A" : _activeMasterUserId)}");
        GUILayout.Label($"<b>Balances:</b> {_primaryWalletName}: <b>{_primaryBalance}</b> | {_secondaryWalletName}: <b>{_secondaryBalance}</b> | Global: <b>{_globalBalance} {_globalCurrency}</b>");
        GUILayout.EndVertical();

        GUILayout.Space(4);

        // Subsystem Tab Toolbar
        _selectedTab = GUILayout.Toolbar(_selectedTab, _tabNames, GUILayout.Height(36));
        GUILayout.Space(8);

        switch (_selectedTab)
        {
            case 0: DrawIdentityTab(); break;
            case 1: DrawEconomyTab(); break;
            case 2: DrawStreakAndCatalogTab(); break;
            case 3: DrawTimeAndTelemetryTab(); break;
            case 4: DrawLogsTab(); break;
        }

        GUILayout.EndScrollView();
        GUILayout.EndArea();

        // Reset GUI matrix so other OnGUI scripts aren't affected
        GUI.matrix = Matrix4x4.identity;
    }

    private void DrawIdentityTab()
    {
        GUILayout.Label("<b>Player Credentials & Inputs:</b>");

        GUILayout.BeginHorizontal();
        GUILayout.Label("Name:", GUILayout.Width(75));
        _formName = GUILayout.TextField(_formName);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("Email:", GUILayout.Width(75));
        _formEmail = GUILayout.TextField(_formEmail);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("Password:", GUILayout.Width(75));
        _formPassword = GUILayout.TextField(_formPassword);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("New Pwd:", GUILayout.Width(75));
        _formNewPassword = GUILayout.TextField(_formNewPassword);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("OTP Code:", GUILayout.Width(75));
        _formOtp = GUILayout.TextField(_formOtp);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("Reset Tkn:", GUILayout.Width(75));
        _formResetToken = GUILayout.TextField(_formResetToken);
        GUILayout.EndHorizontal();

        GUILayout.Space(8);

        GUILayout.Label("<b>Guest & Session Management:</b>");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Guest Login", GUILayout.Height(28))) OnBtnGuestLoginClicked();
        if (GUILayout.Button("Session Restore", GUILayout.Height(28))) OnBtnRestoreSessionClicked();
        if (GUILayout.Button("Delete Profile", GUILayout.Height(28))) OnBtnDeleteAccountClicked();
        GUILayout.EndHorizontal();

        GUILayout.Label("<b>Email Authentication & OTP:</b>");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("1. Signup", GUILayout.Height(28))) OnBtnSignupClicked();
        if (GUILayout.Button("2. Verify OTP", GUILayout.Height(28))) OnBtnVerifyOtpClicked();
        if (GUILayout.Button("3. Email Login", GUILayout.Height(28))) OnBtnLoginClicked();
        GUILayout.EndHorizontal();

        GUILayout.Label("<b>Magic Login OTP:</b>");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Request Magic OTP", GUILayout.Height(28))) OnBtnRequestMagicOtpClicked();
        if (GUILayout.Button("Verify Magic OTP", GUILayout.Height(28))) OnBtnVerifyMagicOtpClicked();
        GUILayout.EndHorizontal();

        GUILayout.Label("<b>Guest Account Conversion:</b>");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Link Guest to Email", GUILayout.Height(28))) OnBtnLinkEmailClicked();
        if (GUILayout.Button("Verify Link OTP", GUILayout.Height(28))) OnBtnVerifyLinkOtpClicked();
        GUILayout.EndHorizontal();

        GUILayout.Label("<b>Password Recovery:</b>");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Forgot Password", GUILayout.Height(28))) OnBtnForgotPasswordClicked();
        if (GUILayout.Button("Verify Reset OTP", GUILayout.Height(28))) OnBtnVerifyResetOtpClicked();
        if (GUILayout.Button("Set New Password", GUILayout.Height(28))) OnBtnResetPasswordClicked();
        GUILayout.EndHorizontal();

        GUILayout.Label("<b>Social OAuth Logins:</b>");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Google OAuth Login", GUILayout.Height(28))) OnBtnGoogleOAuthClicked();
        if (GUILayout.Button("Apple OAuth Login", GUILayout.Height(28))) OnBtnAppleOAuthClicked();
        GUILayout.EndHorizontal();
    }

    private void DrawEconomyTab()
    {
        GUILayout.Label("<b>Currency Balances:</b>");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Refresh Balances from Server", GUILayout.Height(28))) OnBtnGetBalanceClicked();
        GUILayout.EndHorizontal();

        GUILayout.Space(8);
        GUILayout.Label("<b>Economy Action Claim:</b>");
        GUILayout.BeginHorizontal();
        GUILayout.Label("Action Key:", GUILayout.Width(80));
        _formActionKey = GUILayout.TextField(_formActionKey);
        if (GUILayout.Button("Claim Action", GUILayout.Width(130), GUILayout.Height(24))) OnBtnClaimActionClicked();
        GUILayout.EndHorizontal();

        GUILayout.Space(8);
        GUILayout.Label("<b>Direct Transact (Credit / Debit):</b>");
        GUILayout.BeginHorizontal();
        GUILayout.Label("Tier:", GUILayout.Width(40));
        if (GUILayout.Button(_formTransactTier == "game" ? "[Tier: Game]" : "Tier: Game", GUILayout.Width(100))) _formTransactTier = "game";
        if (GUILayout.Button(_formTransactTier == "global" ? "[Tier: Global]" : "Tier: Global", GUILayout.Width(100))) _formTransactTier = "global";
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("Op:", GUILayout.Width(40));
        if (GUILayout.Button(_formTransactOp == "CREDIT" ? "[CREDIT]" : "CREDIT", GUILayout.Width(100))) _formTransactOp = "CREDIT";
        if (GUILayout.Button(_formTransactOp == "DEBIT" ? "[DEBIT]" : "DEBIT", GUILayout.Width(100))) _formTransactOp = "DEBIT";
        GUILayout.Label("Amount:", GUILayout.Width(60));
        _formTransactAmount = GUILayout.TextField(_formTransactAmount, GUILayout.Width(80));
        if (GUILayout.Button("Transact", GUILayout.Height(24))) OnBtnTransactClicked();
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        GUILayout.Label("<b>Transaction Ledger History:</b>");
        if (GUILayout.Button("Fetch Recent Ledger Entries", GUILayout.Height(26))) OnBtnGetLedgerClicked();
        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label(_lastLedgerSummary);
        GUILayout.EndVertical();
    }

    private void DrawStreakAndCatalogTab()
    {
        GUILayout.Label("<b>Daily Streaks Reward Engine:</b>");
        if (GUILayout.Button("★ Claim Daily Streak (Authoritative)", GUILayout.Height(32)))
        {
            OnBtnClaimStreakClicked();
        }

        GUILayout.Space(14);
        GUILayout.Label("<b>Ecosystem Game Catalog:</b>");
        GUILayout.BeginHorizontal();
        GUILayout.Label("Page:", GUILayout.Width(45));
        int.TryParse(GUILayout.TextField(_catalogPage.ToString(), GUILayout.Width(40)), out _catalogPage);
        GUILayout.Label("Limit:", GUILayout.Width(45));
        int.TryParse(GUILayout.TextField(_catalogLimit.ToString(), GUILayout.Width(40)), out _catalogLimit);
        if (GUILayout.Button("Fetch Catalog", GUILayout.Height(26))) OnBtnGetCatalogClicked();
        GUILayout.EndHorizontal();

        GUILayout.Space(6);
        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label(_lastCatalogSummary);
        GUILayout.EndVertical();
    }

    private void DrawTimeAndTelemetryTab()
    {
        GUILayout.Label("<b>Server Time Synchronization:</b>");
        if (GUILayout.Button("Sync Clock with Server (/v1/game/time/sync)", GUILayout.Height(28)))
        {
            OnBtnSyncTimeClicked();
        }
        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label(_lastTimeSyncSummary);
        GUILayout.EndVertical();

        GUILayout.Space(10);
        GUILayout.Label("<b>Automatic Analytics Tracker Diagnostics:</b>");
        GUILayout.BeginVertical(GUI.skin.box);
        GUILayout.Label($"Session ID: {IVXSDK.Analytics.SessionId}");
        GUILayout.Label($"Guest UUID: {IVXSDK.Analytics.GuestUuid}");
        GUILayout.Label($"Heartbeat Interval: {IVXSDK.Analytics.Config.HeartbeatIntervalSec}s | Auto-Exceptions: {IVXSDK.Analytics.Config.AutoCaptureExceptions}");
        GUILayout.Label($"Opt-Out: {IVXSDK.Analytics.Config.OptOut} | Is Paused: {IVXSDK.Analytics.IsPaused}");
        GUILayout.EndVertical();

        GUILayout.Space(8);
        GUILayout.Label("<b>Custom Telemetry Event Ingestion:</b>");
        GUILayout.BeginHorizontal();
        GUILayout.Label("Event:", GUILayout.Width(50));
        _customEventName = GUILayout.TextField(_customEventName, GUILayout.Width(130));
        GUILayout.Label("Param:", GUILayout.Width(50));
        _customEventParam = GUILayout.TextField(_customEventParam, GUILayout.Width(110));
        if (GUILayout.Button("Track Event", GUILayout.Height(24))) OnBtnTrackCustomEventClicked();
        GUILayout.EndHorizontal();

        GUILayout.Space(8);
        GUILayout.Label("<b>Diagnostic Telemetry Actions:</b>");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Force Flush Queue", GUILayout.Height(28))) OnBtnForceFlushTelemetryClicked();
        if (GUILayout.Button("Send Quit Beacon", GUILayout.Height(28))) OnBtnSendBeaconClicked();
        if (GUILayout.Button("Simulate Crash Exception", GUILayout.Height(28))) OnBtnTestCrashReportClicked();
        GUILayout.EndHorizontal();
    }

    private void DrawLogsTab()
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("<b>Console Activity Logs:</b>");
        if (GUILayout.Button("Clear Logs", GUILayout.Width(90), GUILayout.Height(22)))
        {
            _logBuilder.Clear();
            if (textLogs != null) textLogs.text = "";
        }
        GUILayout.EndHorizontal();

        _logScrollPos = GUILayout.BeginScrollView(_logScrollPos, GUI.skin.box, GUILayout.Height(400));
        GUILayout.TextArea(_logBuilder.ToString(), GUI.skin.label);
        GUILayout.EndScrollView();
    }

    #endregion
}