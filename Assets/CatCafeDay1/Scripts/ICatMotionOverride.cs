using UnityEngine;

/// <summary>Lets a game mode borrow a roaming cat's body. CatIndoorRoaming steps aside while IsControlling is true.</summary>
public interface ICatMotionOverride
{
    bool IsControlling { get; }
    bool IsResting { get; }
    string Activity { get; }
    void ApplyRootTurn(Quaternion delta);
    void NotifyPettingContact();
}
