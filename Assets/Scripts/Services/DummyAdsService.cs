using System;
using System.Collections;
using UnityEngine;

public class DummyAdsService : MonoBehaviour, IAdsService
{
    private const float LoadSeconds = 2f;
    private const float WatchSeconds = 1f;
    public bool IsRewardedReady {  get; private set; }

    public void Initialize() => StartCoroutine(Load());

    public void ShowRewarded(Action onReward)
    {
        if (!IsRewardedReady) return;
        IsRewardedReady = false;
        StartCoroutine(Watch(onReward));
    }

    private IEnumerator Load()
    {
        yield return new WaitForSecondsRealtime(LoadSeconds);
        IsRewardedReady = true;
        Debug.Log("Ads (dummy): rewarded ad ready");
    }

    private IEnumerator Watch(Action onReward)
    {
        Debug.Log("Ads (dummy): watching");
        yield return new WaitForSecondsRealtime(WatchSeconds);
        onReward?.Invoke();
        yield return Load();
    }
}
