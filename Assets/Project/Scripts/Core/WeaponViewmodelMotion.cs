using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponViewmodelMotion : MonoBehaviour
{
    [Header("Позиция в кадре (относительно родителя / камеры)")]
    [SerializeField] private Vector3 baseLocalPosition = new Vector3(0.35f, -0.25f, 0.55f);
    [SerializeField] private Vector3 baseLocalRotationEuler = Vector3.zero;

    [Header("Покачивание огнестрела")]
    [SerializeField] private float swayBobSpeed = 7f;
    [SerializeField] private float swayPositionAmount = 0.012f;
    [SerializeField] private float swayRotationAmount = 1.2f;
    [SerializeField] private float recoilKickback = 0.06f;
    [SerializeField] private float recoilPitchKick = -5f;

    [Header("Анимация ближнего боя (выпад + поворот)")]
    [SerializeField] private float meleeThrustDistance = 0.35f;
    [SerializeField] private Vector3 meleeSwingRotationEuler = new Vector3(-25f, 35f, -20f);
    [SerializeField] private float meleeAnimSpeed = 12f;

    private WeaponBase weapon;
    private Vector3 currentPosOffset;
    private Vector3 currentRotOffset;
    private float recoilAmount;
    private float meleeAnimProgress;
    private bool meleeAnimating;
    private float bobPhase;

    private void Awake()
    {
        weapon = GetComponent<WeaponBase>();
        if (weapon == null)
            weapon = GetComponentInParent<WeaponBase>();

        transform.localPosition = baseLocalPosition;
        transform.localRotation = Quaternion.Euler(baseLocalRotationEuler);
    }

    private void OnEnable()
    {
        recoilAmount = 0f;
        meleeAnimating = false;
        meleeAnimProgress = 0f;
        currentPosOffset = Vector3.zero;
        currentRotOffset = Vector3.zero;

        if (weapon != null)
            weapon.OnStateChanged += HandleWeaponStateChanged;
    }

    private void OnDisable()
    {
        if (weapon != null)
            weapon.OnStateChanged -= HandleWeaponStateChanged;
    }

    private void HandleWeaponStateChanged(WeaponBase w)
    {
        if (w == null || w.Config == null) return;

        if (w.Config.weaponClass == WeaponClassType.Melee)
        {
            meleeAnimating = true;
            meleeAnimProgress = 0f;
        }
        else
        {
            recoilAmount = 1f;
        }
    }

    private void Update()
    {
        bool isMelee = weapon != null && weapon.Config != null && weapon.Config.weaponClass == WeaponClassType.Melee;
        bool isMoving = IsPlayerMoving();

        float speedMult = isMoving ? 1.4f : 0.4f;
        bobPhase += Time.deltaTime * swayBobSpeed * speedMult;

        recoilAmount = Mathf.MoveTowards(recoilAmount, 0f, Time.deltaTime * 8f);

        Vector3 targetPos = baseLocalPosition;
        Vector3 targetRot = baseLocalRotationEuler;

        if (!isMelee)
        {
            float bobX = Mathf.Cos(bobPhase) * swayPositionAmount * (isMoving ? 1f : 0.35f);
            float bobY = Mathf.Abs(Mathf.Sin(bobPhase)) * swayPositionAmount * (isMoving ? 1f : 0.35f);
            float tiltZ = Mathf.Sin(bobPhase) * swayRotationAmount * (isMoving ? 1f : 0.35f);

            targetPos += new Vector3(bobX, bobY, -recoilAmount * recoilKickback);
            targetRot += new Vector3(recoilAmount * recoilPitchKick, 0f, tiltZ);
        }
        else
        {
            float idleBobY = Mathf.Sin(bobPhase * 0.7f) * (swayPositionAmount * 0.4f);
            targetPos += new Vector3(0f, idleBobY, 0f);

            if (meleeAnimating)
            {
                meleeAnimProgress += Time.deltaTime * meleeAnimSpeed;
                float curve = Mathf.Sin(Mathf.Clamp01(meleeAnimProgress) * Mathf.PI);

                targetPos += Vector3.forward * (curve * meleeThrustDistance);
                targetRot += meleeSwingRotationEuler * curve;

                if (meleeAnimProgress >= 1f)
                {
                    meleeAnimating = false;
                    meleeAnimProgress = 0f;
                }
            }
        }

        currentPosOffset = Vector3.Lerp(currentPosOffset, targetPos, Time.deltaTime * 16f);
        currentRotOffset = Vector3.Lerp(currentRotOffset, targetRot, Time.deltaTime * 16f);

        transform.localPosition = currentPosOffset;
        transform.localRotation = Quaternion.Euler(currentRotOffset);
    }

    private bool IsPlayerMoving()
    {
        var kb = Keyboard.current;
        if (kb == null) return false;
        return kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed;
    }
}