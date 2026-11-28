using UnityEngine;

/// <summary>
/// Game paused with the shop open. A fresh visit clears the screen and rolls new
/// offers; returning from <see cref="RemoveAmmoState"/> keeps the current offers.
/// The shop counts as completed when the player presses Continue.
/// </summary>
public class ShopState : GameState
{
    readonly bool _freshVisit;

    public ShopState(GameStateManager manager, bool freshVisit = true) : base(manager)
    {
        _freshVisit = freshVisit;
    }

    public override void Enter()
    {
        Time.timeScale = 0f;
        if (_freshVisit) SpawnDirector.ClearField();
        if (Manager.shopView != null) Manager.shopView.Open(_freshVisit);
    }

    public override void Exit()
    {
        if (Manager.shopView != null) Manager.shopView.Close();
    }
}
