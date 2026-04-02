using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayController : MonoBehaviour
{
    // Start is called before the first frame update
    public float moveSpeed;//移动速度
    public float rotateSpeed;//旋转
    private float angleY; // 绕Y轴旋转角度（左右视角控制）
    private float angleX; // 绕X轴旋转角度（上下视角控制）
    public Animator animator;//动画控制器
    public float jumpForce;//跳跃力
    public Rigidbody rigid;//刚体
    public Transform gunPointTrans;//枪口位置
    public GameObject bloodEffectGo;//溅血特效预制体

    public float attackCD;//攻击CD
    public float attackTimer;//记录上一次攻击时间

    public GUNTYPE gunType;

    private Dictionary<GUNTYPE, int> bulletsBag = new Dictionary<GUNTYPE, int>();

    private Dictionary<GUNTYPE, int> bulletsClip = new Dictionary<GUNTYPE, int>();

    public int maxSingleShotBullets;
    public int maxAutoShotBullets;
    public int maxSnipingShotBullets;

    private bool isReloading;//正在填充子弹

    public GameObject[] gunGo;

    public GameObject scope;//倍镜
    public int HP;
    private Dictionary<GUNTYPE, int> gunWeaponDamage = new Dictionary<GUNTYPE, int>();
    public AudioSource audioSource;
    public AudioClip singleShootAudio;
    public AudioClip autoShootAudio;
    public AudioClip snipingShootAudio;
    public AudioClip reloadAudio;
    public AudioClip jumpAudio;
    public AudioSource moveAudioSource;
    public Text playerHPText;
    public Text bulletText;
    public GameObject[] gunUIGos;
    public GameObject bloodUIGo;
    public GameObject scopeUIGo;//倍镜
    public GameObject gameOverPanel;
    void Start()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        bulletsBag.Add(GUNTYPE.SINGLESHOT, 30);
        bulletsBag.Add(GUNTYPE.AUTO, 50);
        bulletsBag.Add(GUNTYPE.SNIPING, 5);
        bulletsClip.Add(GUNTYPE.SINGLESHOT, maxSingleShotBullets);
        bulletsClip.Add(GUNTYPE.AUTO, maxAutoShotBullets);
        bulletsClip.Add(GUNTYPE.SNIPING, maxSnipingShotBullets);
        gunWeaponDamage.Add(GUNTYPE.SINGLESHOT, 2);
        gunWeaponDamage.Add(GUNTYPE.AUTO, 1);
        gunWeaponDamage.Add(GUNTYPE.SNIPING, 5);
    }

    // Update is called once per frame
    void Update()
    {
        PlayerMove();
        LookAround();
        Attack();
        Jump();
        ChangeGun();
        if (Input.GetKeyDown(KeyCode.R))
        {
            Reload();
        }
        OpenOrCloseScope();
    }
    /// <summary>
    /// 玩家移动
    /// </summary>

    private void PlayerMove()
    {
        //玩家垂直轴向输入
        float verticalInput = Input.GetAxis("Vertical");
        //玩家水平轴向输入
        float horizontalInput = Input.GetAxis("Horizontal");
        //玩家在垂直轴向上的位移
        Vector3 movementV = transform.forward * verticalInput * moveSpeed * Time.deltaTime;
        //玩家在水平轴向上的位移
        Vector3 movementH = transform.right * horizontalInput * moveSpeed * Time.deltaTime;
        //把每一秒移动的位移加到位置上
        transform.position += movementV + movementH;
        animator.SetFloat("MoveX", horizontalInput);
        animator.SetFloat("MoveY", verticalInput);
        if (verticalInput > 0 || horizontalInput > 0)
        {
            if (!moveAudioSource.isPlaying)
            {
                moveAudioSource.Play();
            }
        }
        else
        {
            if (moveAudioSource.isPlaying)
            {
                moveAudioSource.Stop();
            }
        }
    }
    /// <summary>
    /// 转头看
    /// </summary>
    private void LookAround()
    {
        // 左右视角控制
        float mouseX = Input.GetAxis("Mouse X"); // 鼠标水平输入
        float lookHAngleY = mouseX * rotateSpeed; // 计算Y轴旋转增量
        angleY = angleY + lookHAngleY; // 更新Y轴旋转角度

        // 上下视角控制（限制角度范围）
        float mouseY = -Input.GetAxis("Mouse Y"); // 鼠标垂直输入（负号调整方向）
        float lookVAngleX = mouseY * rotateSpeed; // 计算X轴旋转增量
        angleX = Mathf.Clamp(angleX + lookVAngleX, -60, 60); // 限制X轴角度在-60~60之间

        // 应用旋转到物体
        transform.eulerAngles = new Vector3(angleX, angleY, transform.eulerAngles.z);
    }
    private void Attack()
    {
        if (!isReloading)
        {
            switch (gunType)
            {
                case GUNTYPE.SINGLESHOT:
                    SingleShotAttack();
                    break;
                case GUNTYPE.AUTO:
                    AutoAttack();
                    break;
                case GUNTYPE.SNIPING:
                    SnipingAttack();
                    break;
                default:
                    break;
            }
        }
        


    }
    private void Jump()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            rigid.AddForce(jumpForce * Vector3.up);
            audioSource.PlayOneShot(jumpAudio);
        }
    }
    private void ChangeGun()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            gunType++;
            if (gunType > GUNTYPE.SNIPING)
            {
                gunType = 0;
            }
            switch (gunType)
            {
                case GUNTYPE.SINGLESHOT:
                    attackCD = 0.2f;
                    ChangeGunGameObject(0);
                    break;
                case GUNTYPE.AUTO:
                    attackCD = 0.1f;
                    ChangeGunGameObject(1);
                    break;
                case GUNTYPE.SNIPING:
                    attackCD = 1f;
                    ChangeGunGameObject(2);
                    break;
                default:
                    break;
            }
        }
    }
    private void ChangeGunGameObject(int gunLevel)
    {
        for (int i = 0; i < gunGo.Length; i++)
        {
            gunGo[i].SetActive(false);
            gunUIGos[i].SetActive(false);
        }
        gunGo[gunLevel].SetActive(true);
        gunUIGos[gunLevel].SetActive(true);
        bulletText.text = "X"+bulletsClip[gunType].ToString();
    }
    private void SingleShotAttack()
    {
        if (Input.GetMouseButtonDown(0) && Time.time - attackTimer >= attackCD)
        {
            if (bulletsClip[gunType] > 0)
            {
                PlaySound(singleShootAudio);
                bulletsClip[gunType]--;
                bulletText.text = "X" + bulletsClip[gunType].ToString();
                animator.SetTrigger("Attack");
                RaycastHit hit;
                attackTimer = Time.time;
                if (Physics.Raycast(gunPointTrans.position, gunPointTrans.forward, out hit, 5))
                {
                    if (hit.collider.CompareTag("Enemy"))
                    {
                        Instantiate(bloodEffectGo, hit.point, Quaternion.identity);
                    }
                }

            }
            else
            {
                Reload();
            }
        }
    }
    private void AutoAttack()
    {
        if (Input.GetMouseButton(0) && Time.time - attackTimer >= attackCD)
        {
            if (bulletsClip[gunType] > 0)
            {
                PlaySound(autoShootAudio);
                bulletsClip[gunType]--;
                bulletText.text = "X" + bulletsClip[gunType].ToString();
                animator.SetBool("AutoAttack", true);
                GunAttack();
            }
            else
            {
                Reload();
            }
        }
        else if (Input.GetMouseButtonUp(0))
        {
            animator.SetBool("AutoAttack", false);
        }
    }
    private void GunAttack()
    {

        animator.SetTrigger("Attack");
        RaycastHit hit;
        attackTimer = Time.time;
        if (Physics.Raycast(gunPointTrans.position, gunPointTrans.forward, out hit, 5))
        {
            if (hit.collider.CompareTag("Enemy"))
            {
                Instantiate(bloodEffectGo, hit.point, Quaternion.identity);
            }
            hit.transform.GetComponent<Enemy>().TakeDamage(gunWeaponDamage[gunType]);
        }
    }

    private void SnipingAttack()
    {
        if (Input.GetMouseButtonDown(0) && Time.time - attackTimer >= attackCD)
        {
            if (bulletsClip[gunType] > 0)
            {
                PlaySound(snipingShootAudio);
                bulletsClip[gunType]--;
                bulletText.text = "X" + bulletsClip[gunType].ToString();
                animator.SetTrigger("SnipingAttack");
                RaycastHit hit;
                attackTimer = Time.time;
                if (Physics.Raycast(gunPointTrans.position, gunPointTrans.forward, out hit, 5))
                {
                    if (hit.collider.CompareTag("Enemy"))
                    {
                        Instantiate(bloodEffectGo, hit.point, Quaternion.identity);
                    }
                }
            }
            else
            {
                Reload();
            }

        }
    }

    private void Reload()
    {
        bool canReload = false;//是否可以装子弹
        switch (gunType)
        {
            case GUNTYPE.SINGLESHOT:
                if (bulletsClip[gunType] < maxSingleShotBullets)
                {
                    canReload = true;
                }
                break;
            case GUNTYPE.AUTO:
                if (bulletsClip[gunType] < maxAutoShotBullets)
                {
                    canReload = true;
                }
                break;
            case GUNTYPE.SNIPING:
                if (bulletsClip[gunType] < maxSnipingShotBullets)
                {
                    canReload = true;
                }
                break;
            default:
                break;
        }
        if (canReload)
        {

            PlaySound(reloadAudio);
            if (bulletsBag[gunType] > 0)//背包里没子弹的时候
            {
                isReloading = true;
                Invoke("RecoverAttackState", 2.667f);
                animator.SetTrigger("Reload");
                switch (gunType)
                {
                    case GUNTYPE.SINGLESHOT:
                        if (bulletsBag[gunType] >= maxSingleShotBullets)
                        {
                            if (bulletsClip[gunType] > 0)
                            {
                                //补充数量
                                int bulletNum = maxSingleShotBullets - bulletsClip[gunType];
                                bulletsBag[gunType] -= bulletNum;
                                bulletsClip[gunType] += bulletNum;
                            }
                            else
                            {
                                bulletsBag[gunType] -= maxSingleShotBullets;
                                bulletsClip[gunType] += maxSingleShotBullets;
                            }
                        }
                        else
                        {
                            //不够加满的时候就把剩余的都填充到弹夹里
                            bulletsClip[gunType] += bulletsBag[gunType];
                            bulletsBag[gunType] = 0;
                        }
                        break;
                    case GUNTYPE.AUTO:
                        if (bulletsBag[gunType] >= maxAutoShotBullets)
                        {
                            if (bulletsClip[gunType] > 0) //如果弹夹里有剩余,补满
                            {
                                //补充数量
                                int bulletNum = maxAutoShotBullets - bulletsClip[gunType];
                                bulletsBag[gunType] -= bulletNum;
                                bulletsClip[gunType] += bulletNum;
                            }
                            else //没剩余,则需要装入最大数量
                            {

                                bulletsBag[gunType] -= maxAutoShotBullets;
                                bulletsClip[gunType] += maxAutoShotBullets;
                            }
                        }
                        else
                        {
                            bulletsClip[gunType] += bulletsBag[gunType];
                            bulletsBag[gunType] = 0;

                        }
                        break;
                    case GUNTYPE.SNIPING:
                        if (bulletsBag[gunType] >= maxSnipingShotBullets)
                        {
                            if (bulletsClip[gunType] > 0) //如果弹夹里有剩余,补满
                            {
                                //补充数量
                                int bulletNum = maxSnipingShotBullets - bulletsClip[gunType];
                                bulletsBag[gunType] -= bulletNum;
                                bulletsClip[gunType] += bulletNum;
                            }
                            else //没剩余,则需要装入最大数量
                            {
                                bulletsBag[gunType] -= maxSnipingShotBullets;
                                bulletsClip[gunType] += maxSnipingShotBullets;
                            }
                        }
                        else
                        {
                            bulletsClip[gunType] += bulletsBag[gunType];
                            bulletsBag[gunType] = 0;
                        }
                        break;
                    default:
                        break;
                }
            }
            bulletText.text = "X" + bulletsClip[gunType].ToString();

        }
        animator.SetBool("AutoAttack", false);
    }
    private void RecoverAttackState()
    {
        isReloading = false;
    }
    private void OpenOrCloseScope()
    {
        if (Input.GetMouseButton(1)&&gunType==GUNTYPE.SNIPING)
        {
            scope.SetActive(true);
            scopeUIGo.SetActive(true);
        }
        else
        {
            scope.SetActive(false);
            scopeUIGo.SetActive(true);
        }
    }
    public void TakeDamage(int value)
    {
        bloodUIGo.SetActive(true);

        Invoke("HideBloodUIGo", 0.5f);
        HP -= value;
        playerHPText.text = HP.ToString();
        if (HP <= 0)
        {
            HP = 0;
            
            gameOverPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        playerHPText.text = HP.ToString();
    }
    public void PlaySound(AudioClip ac)
    {
        audioSource.PlayOneShot(ac);

    }
    private void HideBloodUIGo()
    {
        bloodUIGo.SetActive(false);
    }
    public void Replay()
    {
        SceneManager.LoadScene(0);
    }
}
public enum GUNTYPE
{
    SINGLESHOT,
    AUTO,
    SNIPING
}