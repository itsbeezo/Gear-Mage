using UnityEngine;
using UnityEngine.UI;

public class UnitBase : MonoBehaviour
{
    [SerializeField] private int unitIndex;
    [SerializeField] private float maxHP;
    private float currentHP;
    [SerializeField] private float attack;
    [SerializeField] private float moveSpeed;
    private int moveRate = 5;
    private int moveRateStep;
    [SerializeField] private float attackRate;
    private float attackRateStep;
    private bool isColliding = false;
    private GameObject currentEnemyGO;
    private UnitBase currentEnemy;
    private BaseBase currentBase;
    [SerializeField] private Image healthBar;
    private UnitPlayer[] PlayerList;
    private UnitEnemy[] EnemyList;
    //Archer Stuff
    private bool inAttackRange = false;
    [SerializeField] private float range;
    [SerializeField] private ProjectileBase projectile;
    private ProjectileBase thisProjectile;
    [Tooltip("Read-only: the bonus the producing gear chain passed in at spawn.")]
    [SerializeField] private StatBlock gearBonus;

    // Called right after Instantiate, before Start: the bonus of the gear chain that produced this unit.
    public void SetGearBonus(StatBlock bonus)
    {
        gearBonus = bonus;
    }

    // Stats are resolved once at spawn [R16]: the fields below then hold base + bonus (zero for enemies).
    private void Start()
    {
        StatBlock bonus = ModifierManager.instance.BonusFor(TryGetComponent(out UnitPlayer _)).Plus(gearBonus);
        maxHP += bonus.maxHp;
        attack += bonus.attack;
        moveSpeed += bonus.moveSpeed;
        attackRate = bonus.AttackRate(attackRate);
        currentHP = maxHP;
    }
    private void FixedUpdate()
    {
        PlayerList = FindObjectsByType<UnitPlayer>();
        EnemyList = FindObjectsByType<UnitEnemy>();

        if(UnitManager.instance.GetUnitsCanMove() && !isColliding)
            moveRateStep += 1;
        if (isColliding || (this.TryGetComponent(out UnitArcher unitArcher) && inAttackRange))
            attackRateStep += 1;

        if (this.TryGetComponent(out UnitPlayer unitPlayer))
        {
            if (this.TryGetComponent(out UnitSoldier unitSoldier) || this.TryGetComponent(out UnitTank unitTank))
            {
                if (moveRateStep >= moveRate && !isColliding && UnitManager.instance.GetUnitsCanMove())
                {
                    if (EnemyList.Length <= 0)
                        this.GetComponent<Rigidbody2D>().linearVelocity = (EnemyBase.instance.transform.position - this.transform.position) / Mathf.Max(((EnemyBase.instance.transform.position - this.transform.position).magnitude / moveSpeed), Time.fixedDeltaTime);
                    else
                        this.GetComponent<Rigidbody2D>().linearVelocity = (GetClosestEnemy(this).transform.position - this.transform.position) / Mathf.Max(((GetClosestEnemy(this).transform.position - this.transform.position).magnitude / moveSpeed), Time.fixedDeltaTime);
                    moveRateStep = 0;
                }
                if (attackRateStep >= attackRate)
                {
                    if (currentEnemyGO.TryGetComponent(out UnitBase unitBase))
                    {
                        currentEnemy = unitBase;
                        currentEnemy.SetHP(currentEnemy.GetCurrentHP() - GetAttack());
                    }
                    else if (currentEnemyGO.TryGetComponent(out BaseBase baseBase))
                    {
                        currentBase = baseBase;
                        currentBase.SetHP(currentBase.GetCurrentHP() - GetAttack());
                        CurrencyManager.instance.AddGold(1, transform.position);
                    }
                    attackRateStep = 0;
                }
            }
            if(this.TryGetComponent(out UnitArcher unitArcher1))
            {
                inAttackRange = IsInRange();
                if (moveRateStep >= moveRate && !isColliding && UnitManager.instance.GetUnitsCanMove() && !inAttackRange)
                {
                    if (EnemyList.Length <= 0)
                        this.GetComponent<Rigidbody2D>().linearVelocity = (EnemyBase.instance.transform.position - this.transform.position) / Mathf.Max(((EnemyBase.instance.transform.position - this.transform.position).magnitude / moveSpeed), Time.fixedDeltaTime);
                    else
                        this.GetComponent<Rigidbody2D>().linearVelocity = (GetClosestEnemy(this).transform.position - this.transform.position) / Mathf.Max(((GetClosestEnemy(this).transform.position - this.transform.position).magnitude / moveSpeed), Time.fixedDeltaTime);
                    moveRateStep = 0;
                }
                if (attackRateStep >= attackRate)
                {
                    SpawnProjectile();
                    attackRateStep = 0;
                }
                if (isColliding || inAttackRange)
                {
                    this.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                }
            }
        }
        else if (this.TryGetComponent(out UnitEnemy unitEnemy))
        {
            if (this.TryGetComponent(out UnitSoldier unitSoldier) || this.TryGetComponent(out UnitTank unitTank))
            {
                if (moveRateStep >= moveRate && !isColliding && UnitManager.instance.GetUnitsCanMove())
                {
                    if (PlayerList.Length <= 0)
                        this.GetComponent<Rigidbody2D>().linearVelocity = (PlayerBase.instance.transform.position - this.transform.position) / Mathf.Max(((PlayerBase.instance.transform.position - this.transform.position).magnitude / moveSpeed), Time.fixedDeltaTime);
                    else
                        this.GetComponent<Rigidbody2D>().linearVelocity = (GetClosestPlayer(this).transform.position - this.transform.position) / Mathf.Max(((GetClosestPlayer(this).transform.position - this.transform.position).magnitude / moveSpeed), Time.fixedDeltaTime);
                }
                if (attackRateStep >= attackRate)
                {
                    if (currentEnemyGO.TryGetComponent(out UnitBase unitBase))
                    {
                        currentEnemy = currentEnemyGO.GetComponent<UnitBase>();
                        currentEnemy.SetHP(currentEnemy.GetCurrentHP() - GetAttack());
                    }
                    else if (currentEnemyGO.TryGetComponent(out BaseBase baseBase))
                    {
                        currentBase = currentEnemyGO.GetComponent<BaseBase>();
                        currentBase.SetHP(currentBase.GetCurrentHP() - GetAttack());
                    }
                    attackRateStep = 0;
                }
            }
            else if(this.TryGetComponent(out UnitArcher unitArcher1))
            {
                inAttackRange = IsInRange();
                if (moveRateStep >= moveRate && !isColliding && UnitManager.instance.GetUnitsCanMove() && !inAttackRange)
                {
                    if (PlayerList.Length <= 0)
                        this.GetComponent<Rigidbody2D>().linearVelocity = (PlayerBase.instance.transform.position - this.transform.position) / Mathf.Max(((PlayerBase.instance.transform.position - this.transform.position).magnitude / moveSpeed), Time.fixedDeltaTime);
                    else
                        this.GetComponent<Rigidbody2D>().linearVelocity = (GetClosestPlayer(this).transform.position - this.transform.position) / Mathf.Max(((GetClosestPlayer(this).transform.position - this.transform.position).magnitude / moveSpeed), Time.fixedDeltaTime);
                    moveRateStep = 0;
                }
                if (attackRateStep >= attackRate)
                {
                    SpawnProjectile();
                    attackRateStep = 0;
                }
                if (isColliding || inAttackRange)
                {
                    this.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                }
            }
        }

        if(isColliding)//Freeze movement when colliding with another object
        {
            this.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            this.GetComponent<Rigidbody2D>().freezeRotation = true;
        }
        if(UnitManager.instance.GetUnitsCanMove() == false)
        {
            this.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        }

        if (currentHP <= 0)//Destroy when HP is zero
        {
            DestroySelf();

            UnitManager.instance.totalUnitsalive -= 1;
        }
        healthBar.fillAmount = currentHP / maxHP;//Update the healthbar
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
    private UnitPlayer GetClosestPlayer(UnitBase enemy)
    {
        Vector2 heading;
        float distanceBetween = 100;
        float distanceBetweenTemp;
        int index = 0;
        for (int i = 0; i < PlayerList.Length; i++)
        {
            heading = PlayerList[i].transform.position - enemy.transform.position;
            distanceBetweenTemp = heading.sqrMagnitude;
            if(distanceBetweenTemp < distanceBetween)
            {
                index = i;
            }
        }
        return PlayerList[index];
    }
    private UnitEnemy GetClosestEnemy(UnitBase player)
    {
        Vector2 heading;
        float distanceBetween = 100;
        float distanceBetweenTemp;
        int index = 0;
        for (int i = 0; i < EnemyList.Length; i++)
        {
            heading = EnemyList[i].transform.position - player.transform.position;
            distanceBetweenTemp = heading.sqrMagnitude;
            if (distanceBetweenTemp < distanceBetween)
            {
                index = i;
            }
        }
        return EnemyList[index];
    }
    private bool IsInRange()
    {
        if(this.TryGetComponent(out UnitPlayer unitPlayer))
        {
            if (EnemyList.Length > 0)
            {
                if ((GetClosestEnemy(this).transform.position - this.transform.position).sqrMagnitude <= range)
                    return true;
                else
                    return false;
            }
            else
            {
                if (GameManager.instance.GetState() != GameManager.State.Wave)
                {
                    return false;
                }
                else 
                { 
                    if((EnemyBase.instance.transform.position - this.transform.position).sqrMagnitude <= range)
                        return true;
                    else
                        return false;
                }
            }
        }
        else if(this.TryGetComponent(out UnitEnemy unitEnemy))
        {
            if(PlayerList.Length > 0)
            {
                if((GetClosestPlayer(this).transform.position - this.transform.position).sqrMagnitude <= range)
                    return true;
                else
                    return false;
            }
            else
            {
                if (GameManager.instance.GetState() != GameManager.State.Wave)
                {
                    return false;
                }
                else
                {
                    if ((PlayerBase.instance.transform.position - this.transform.position).sqrMagnitude <= range)
                        return true;
                    else
                        return false;
                }
            }
        }
        else
        {
            return false;
        }
    }
    private void SpawnProjectile()
    {
        thisProjectile = Instantiate(projectile, this.transform.position, Quaternion.identity);
        thisProjectile.SetAttack(attack);
        if (this.TryGetComponent(out UnitPlayer unitPlayer))
        {
            if (EnemyList.Length > 0)
                thisProjectile.SetTarget(GetClosestEnemy(this).gameObject);
            else
                thisProjectile.SetTarget(EnemyBase.instance.gameObject);
        }
        else if(this.TryGetComponent(out UnitEnemy unitEnemy))
        {
            if (PlayerList.Length > 0)
                thisProjectile.SetTarget(GetClosestPlayer(this).gameObject);
            else
                thisProjectile.SetTarget(PlayerBase.instance.gameObject);
        }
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
    public void DestroySelf()
    {
        //Checks if defeated unit is from enemy or player 
        if (TryGetComponent(out UnitEnemy enemy))
        {
            if(TryGetComponent(out UnitSoldier soldier))
                CurrencyManager.instance.AddGold(10, transform.position);
            if (TryGetComponent(out UnitTank tank))
                CurrencyManager.instance.AddGold(30, transform.position);
        }
        Destroy(gameObject);
    }

}
