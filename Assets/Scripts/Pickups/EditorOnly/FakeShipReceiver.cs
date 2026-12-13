#if UNITY_EDITOR
using UnityEngine;

// Test double (edit mode only; Unity cannot add MonoBehaviours from Editor folders). Stands in for A's ship until PlayerHealth/PlayerWeapons implement the contract.
[AddComponentMenu("")]
public class FakeShipReceiver : MonoBehaviour, IShieldReceiver, ILaserReceiver
{
    public int restoreCalls, upgradeCalls, lastAmount;
    public bool result = true;

    public bool Restore(int amount)
    {
        restoreCalls++;
        lastAmount = amount;
        return result;
    }

    public bool UpgradeLaser()
    {
        upgradeCalls++;
        return result;
    }
}
#endif
