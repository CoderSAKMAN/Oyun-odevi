using UnityEngine;

public class StatesController : MonoBehaviour
{
    public enum StateNames
    {
        miniMap,
        X2HP,
        X2SP,
        X2MP,
        X2Attack,
        SpecialAttack
    }

    [SerializeField] private GameObject miniMapObject;
    [SerializeField] private GameObject x2HpObject;
    [SerializeField] private GameObject x2SpObject;
    [SerializeField] private GameObject x2MpObject;
    [SerializeField] private GameObject x2AttackObject;
    [SerializeField] private GameObject specialAttackObject;

    public bool miniMap { get; private set; }
    public bool X2HP { get; private set; }
    public bool X2SP { get; private set; }
    public bool X2MP { get; private set; }
    public bool X2Attack { get; private set; }
    public bool SpecialAttack { get; private set; }

    private void Awake()
    {
        SetState(StateNames.miniMap, false);
        SetState(StateNames.X2HP, false);
        SetState(StateNames.X2SP, false);
        SetState(StateNames.X2MP, false);
        SetState(StateNames.X2Attack, false);
        SetState(StateNames.SpecialAttack, false);
    }

    public void SetState(StateNames stateName, bool isActive)
    {
        switch (stateName)
        {
            case StateNames.miniMap:
                miniMap = isActive;
                SetObjectActive(miniMapObject, isActive);
                break;

            case StateNames.X2HP:
                X2HP = isActive;
                SetObjectActive(x2HpObject, isActive);
                break;

            case StateNames.X2SP:
                X2SP = isActive;
                SetObjectActive(x2SpObject, isActive);
                break;

            case StateNames.X2MP:
                X2MP = isActive;
                SetObjectActive(x2MpObject, isActive);
                break;

            case StateNames.X2Attack:
                X2Attack = isActive;
                SetObjectActive(x2AttackObject, isActive);
                break;

            case StateNames.SpecialAttack:
                SpecialAttack = isActive;
                SetObjectActive(specialAttackObject, isActive);
                break;
        }
    }

    private void SetObjectActive(GameObject target, bool isActive)
    {
        if (target != null && target.activeSelf != isActive)
        {
            target.SetActive(isActive);
        }
    }
}
