using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum UnitTeam
{
    Player,
    Enemy,
}

public enum UnitRole
{
    Melee,
    Tank,
    Archer,
}

public class UnitBase : MonoBehaviour
{
    [Header("Identity")]
    [Tooltip("Replaces the UnitPlayer/UnitEnemy marker components [R22].")]
    [SerializeField] private UnitTeam team;
    [Tooltip("Replaces the UnitSoldier/UnitTank/UnitArcher marker components [R22].")]
    [SerializeField] private UnitRole role;

    [Header("Stats")]
    [SerializeField] private int unitIndex;
    [SerializeField] private float maxHP;
    private float currentHP;
    [SerializeField] private float attack;
    [SerializeField] private float moveSpeed;
    private int moveRate = 5;
    private int moveRateStep;
    [SerializeField] private float attackRate;
    private float attackRateStep;
    [Tooltip("Read-only: the bonus the producing gear chain passed in at spawn.")]
    [SerializeField] private StatBlock gearBonus;

    private bool isColliding = false;
    private bool isDead;
    private GameObject currentEnemyGO;
    private Rigidbody2D body;
    [SerializeField] private Image healthBar;

    //Archer Stuff
    private bool inAttackRange = false;
    [SerializeField] private float range;
    [SerializeField] private ProjectileBase projectile;

    public UnitTeam Team
    {
        get { return team; }
    }

    public UnitRole Role
    {
        get { return role; }
    }

    // Called right after Instantiate, before Start: the bonus of the gear chain that produced this unit.
    public void SetGearBonus(StatBlock bonus)
    {
        gearBonus = bonus;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        if (UnitManager.instance != null) UnitManager.instance.Register(this);
    }

    private void OnDisable()
    {
        if (UnitManager.instance != null) UnitManager.instance.Unregister(this);
    }

    // Stats are resolved once at spawn [R16]: the fields below then hold base + bonus (zero for enemies).
    private void Start()
    {
        StatBlock bonus = ModifierManager.instance.BonusFor(team == UnitTeam.Player).Plus(gearBonus);
        maxHP += bonus.maxHp;
        attack += bonus.attack;
        moveSpeed += bonus.moveSpeed;
        attackRate = bonus.AttackRate(attackRate);
        currentHP = maxHP;
    }

    private void FixedUpdate()
    {
        bool canMove = UnitManager.instance.GetUnitsCanMove();

        if (canMove && !isColliding)
            moveRateStep += 1;
        if (isColliding || (role == UnitRole.Archer && inAttackRange))
            attackRateStep += 1;

        if (role == UnitRole.Archer) ArcherTick(canMove);
        else MeleeTick(canMove);

        if (isColliding)//Freeze movement when colliding with another object
        {
            body.linearVelocity = Vector2.zero;
            body.freezeRotation = true;
        }
        if (!canMove)
        {
            body.linearVelocity = Vector2.zero;
        }

        if (currentHP <= 0)//Destroy when HP is zero
        {
            DestroySelf();
        }
        healthBar.fillAmount = currentHP / maxHP;//Update the healthbar
    }

    // Melee and tank: walk to the closest opponent (or its base), hit what they touch.
    private void MeleeTick(bool canMove)
    {
        if (moveRateStep >= moveRate && !isColliding && canMove)
        {
            MoveToward(CurrentTargetPosition());
            moveRateStep = 0; // enemies used to skip this and re-aim every tick [U1]
        }
        if (attackRateStep >= attackRate)
        {
            HitCurrentContact();
            attackRateStep = 0;
        }
    }

    private void ArcherTick(bool canMove)
    {
        inAttackRange = IsInRange();
        if (moveRateStep >= moveRate && !isColliding && canMove && !inAttackRange)
        {
            MoveToward(CurrentTargetPosition());
            moveRateStep = 0;
        }
        if (attackRateStep >= attackRate)
        {
            SpawnProjectile();
            attackRateStep = 0;
        }
        if (isColliding || inAttackRange)
        {
            body.linearVelocity = Vector2.zero;
        }
    }

    // Same formula as before: reach the target in (distance / moveSpeed) seconds, never in less than one tick.
    private void MoveToward(Vector3 target)
    {
        Vector3 delta = target - transform.position;
        body.linearVelocity = delta / Mathf.Max(delta.magnitude / moveSpeed, Time.fixedDeltaTime);
    }

    // Closest-opponent search [U1]. The old GetClosestPlayer/GetClosestEnemy never updated the best
    // distance (they returned the last unit within 10 units, not the closest) and ignored anything farther.
    public static UnitBase Closest(Vector2 from, List<UnitBase> candidates)
    {
        UnitBase best = null;
        float bestDistance = float.MaxValue;

        foreach (UnitBase candidate in candidates)
        {
            if (candidate == null) continue; // destroyed this frame

            float distance = ((Vector2)candidate.transform.position - from).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }
        return best;
    }

    private UnitBase ClosestOpponent()
    {
        return Closest(transform.position, UnitManager.instance.OpponentsOf(team));
    }

    private Transform OpponentBase()
    {
        return team == UnitTeam.Player ? EnemyBase.instance.transform : PlayerBase.instance.transform;
    }

    private Vector3 CurrentTargetPosition()
    {
        UnitBase target = ClosestOpponent();
        return target != null ? target.transform.position : OpponentBase().position;
    }

    private void HitCurrentContact()
    {
        if (currentEnemyGO == null) return;

        if (currentEnemyGO.TryGetComponent(out UnitBase unit))
        {
            unit.SetHP(unit.GetCurrentHP() - attack);
        }
        else if (currentEnemyGO.TryGetComponent(out BaseBase baseBase))
        {
            baseBase.SetHP(baseBase.GetCurrentHP() - attack);
            if (team == UnitTeam.Player) CurrencyManager.instance.AddGold(1, transform.position);
        }
    }

    private bool IsInRange()
    {
        UnitBase target = ClosestOpponent();
        if (target != null)
        {
            return (target.transform.position - transform.position).sqrMagnitude <= range;
        }
        if (GameManager.instance.GetState() != GameManager.State.Wave) return false;
        return (OpponentBase().position - transform.position).sqrMagnitude <= range;
    }

    private void SpawnProjectile()
    {
        ProjectileBase shot = Instantiate(projectile, transform.position, Quaternion.identity);
        shot.SetAttack(attack);
        UnitBase target = ClosestOpponent();
        shot.SetTarget(target != null ? target.gameObject : OpponentBase().gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        currentEnemyGO = collision.gameObject;
        isColliding = true;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        currentEnemyGO = collision.gameObject;
        isColliding = true;
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        isColliding = false;
        attackRateStep = 0;
    }

    public float GetCurrentHP()
    {
        return currentHP;
    }

    public float GetMaxHP()
    {
        return maxHP;
    }

    public void SetHP(float newHP)
    {
        currentHP = newHP;
    }

    public float GetAttack()
    {
        return attack;
    }

    // Killed in combat: enemies pay gold by role.
    public void DestroySelf()
    {
        if (isDead) return; // FixedUpdate can run again before Destroy applies; pay once
        isDead = true;

        if (team == UnitTeam.Enemy)
        {
            if (role == UnitRole.Melee) CurrencyManager.instance.AddGold(10, transform.position);
            if (role == UnitRole.Tank) CurrencyManager.instance.AddGold(30, transform.position);
        }
        Destroy(gameObject);
    }
}
