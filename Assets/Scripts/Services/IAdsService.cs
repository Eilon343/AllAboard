using System;
using UnityEngine;

public interface IAdsService
{
    bool IsRewardedReady { get; }
    void Initialize();
    void ShowRewarded(Action onReward);
}
