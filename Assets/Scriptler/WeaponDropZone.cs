// WeaponDropZone.cs (Box Placement Area'ya eklenir)
using UnityEngine;

public class WeaponDropZone : MonoBehaviour
{
    public WeaponSafetyStation weaponStation;
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<WeaponSafetyStation>() == null)
            return; // Weapon değilse exit
        
        // Weapon bu zone'a girdi, kutulama dene
        weaponStation.OnWeaponBoxPlacementAttempt();
    }
}
