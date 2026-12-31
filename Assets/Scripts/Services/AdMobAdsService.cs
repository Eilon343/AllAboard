using UnityEngine;
using System;
using System.Collections;
using System.Collections.Concurrent;
using GoogleMobileAds.Api;


public class AdMobAdsService : MonoBehaviour, IAdsService
{
    // Google's test unit. Never put a real ad unit ID in the repo.
    private const string RewardedTestUnitId = "ca-app-pub-3940256099942544/5224354917";
    private const int MaxRetries = 3;
    private const float RetrySeconds = 30f;
    private const double AdLifetimeMinutes = 55;   // Google: ads expire after an hour

    // Google raises its events on a background thread. Update runs them on Unity's thread.
    private readonly ConcurrentQueue<Action> _mainThread = new ConcurrentQueue<Action>();

    private RewardedAd _rewarded;
    private DateTime _expiresAt;
    private Coroutine _retry;
    private int _retires;
    private bool _initialized;
    private bool _isLoading;
    private bool _isShowing;

    public bool IsRewardedReady => !_isShowing && _rewarded != null && _rewarded.CanShowAd();

    public void Initialize()
    {
        MobileAds.Initialize(status => _mainThread.Enqueue(() =>
        {
            if (status == null)
            {
                Debug.LogError("Ads: initialization error");
                return;
            }
            _initialized = true;
            LoadRewarded();
        }));
    }

    public void ShowRewarded(Action onReward)
    {
        if (!IsRewardedReady) return;
        _isShowing = true;
        // The only place that pays: Google says the player earned the reward.
        _rewarded.Show(reward => _mainThread.Enqueue(onReward));
    }

    private void Update()
    {
        while (_mainThread.TryDequeue(out Action action))
            action();

        if (_rewarded != null && !_isShowing && DateTime.UtcNow > _expiresAt)
            LoadRewarded();
    }

    // Back in the game: if every retry failed while offline, try again.
    private void OnApplicationPause(bool pause)
    {
        if (pause || _isShowing || _rewarded != null) return;
        _retires = 0;
        LoadRewarded();
    }

    private void LoadRewarded()
    {
        if (!_initialized || _isLoading) return;
        if (_retry != null) StopCoroutine(_retry);
        _retry = null;

        DestroyAd();
        _isLoading = true;
        RewardedAd.Load(RewardedTestUnitId, new AdRequest(), (ad, error) => _mainThread.Enqueue(() => OnLoaded(ad, error)));
    }

    private void OnLoaded(RewardedAd ad, LoadAdError error)
    {
        _isLoading = false;
        if (error != null || ad == null)
        {
            Debug.LogWarning($"Ads: rewarded ad did not load: {error}");
            if (_retires++ < MaxRetries) _retry = StartCoroutine(RetryLater());
            return;
        }

        _retires = 0;
        _rewarded = ad;
        _expiresAt = DateTime.UtcNow.AddMinutes(AdLifetimeMinutes);
        ad.OnAdFullScreenContentClosed += () => _mainThread.Enqueue(OnAdFinished);
        ad.OnAdFullScreenContentFailed += adError => _mainThread.Enqueue(() =>
        {
            Debug.LogWarning($"Ads: rewarded ad did not open: {adError}");
            OnAdFinished();
        });
        Debug.Log("Rewarded ad loaded.");
    }

    // Closed or failed to open: an ad shows only once, so load the next one.
    private void OnAdFinished()
    {
        _isShowing = false;
        LoadRewarded();
    }

    // Realtime: the pause menu and the booster cards set timeScale to 0.
    private IEnumerator RetryLater()
    {
        yield return new WaitForSecondsRealtime(RetrySeconds);
        LoadRewarded();
    }

    private void DestroyAd()
    {
        _rewarded?.Destroy();
        _rewarded = null;
    }

    private void OnDestroy() => DestroyAd();
}
