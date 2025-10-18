using UnityEngine;
using UnityEngine.AI; // NavMeshAgentを使用するために必要
using System.Collections; // コルーチンのために必要

public class EnemyController : MonoBehaviour
{
    public int enemyHP = 5; //敵のHP
    public float enemySpeed = 5.0f; //敵のスピード
    bool isDamage;　//ダメージ中フラグ

    public GameObject body; //点滅されるbody

    GameObject player;      // プレイヤーのTransformをInspectorから設定
    NavMeshAgent navMeshAgent;     // NavMeshAgentコンポーネンス

    public float detectionRange = 80f;     // プレイヤーを検知する距離

    bool isAttack; //攻撃中フラグ
    public float attackRange = 30f;         // 攻撃を開始する距離
    public float stopRange = 5f; //接近限界距離
    public GameObject bulletPrefab;     // 発射する弾のPrefab
    public GameObject gate;            // 弾を発射する位置
    public float bulletSpeed = 100f;    // 発射する弾の速度 
    public float fireInterval = 2.0f; //弾を発射するインターバル
    bool lockOn = true; //ターゲット

    float timer; //時間経過

    public GameObject flamePrefab; //爆発エフェクト
    public Animator anime; //アニメーター

    GameObject gameMgr; //ゲームマネージャー

    AudioSource audioSource;
    public AudioClip se_Shot;
    public AudioClip se_Damage;
    public AudioClip se_Explosion;

    void Start()
    {
        // NavMeshAgentコンポーネントを取得
        navMeshAgent = GetComponent<NavMeshAgent>();

        //GameManager情報を取得
        gameMgr = GameObject.FindGameObjectWithTag("GM");

        //Player情報を取得
        player = GameObject.FindGameObjectWithTag("Player");

        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (GameManager.gameState != GameState.playing) return;
        if (player == null) return;
        if (enemyHP <= 0) return;

        // ダメージ中の点滅処理
        if (isDamage)
        {
            Blinking();
        }


        // プレイヤーとの距離を計算
        float distanceToPlayer = Vector3.Distance(transform.position, player.transform.position);

        // プレイヤーが検知範囲内にいるか
        if (distanceToPlayer <= detectionRange)
        {
            anime.SetBool("walk", true);

            navMeshAgent.speed = enemySpeed; //基本的なスピードを決める

            if (lockOn)
            {
                //プレイヤーの方を向く
                transform.LookAt(player.transform.position);
            }
            // 攻撃範囲内にいるか
            if (distanceToPlayer <= attackRange)
            {
                if (isAttack) return;


                // 攻撃範囲内では移動をゆっくりにする
                navMeshAgent.speed = 2.0f; //基本的なスピードを決める

                if (distanceToPlayer <= stopRange)
                {
                    // 超接近の限界距離なら移動を停止
                    navMeshAgent.isStopped = true;
                    anime.SetBool("walk", false);
                }
                else
                {
                    // 攻撃範囲外なら追従を再開
                    navMeshAgent.isStopped = false;
                }
                timer += Time.deltaTime; //時間経過
                if (timer >= fireInterval) //インターバル時間がきたら
                {
                    StartCoroutine(Attack()); //攻撃
                }
            }
            else //攻撃範囲外
            {
                // 攻撃範囲外なら追従を再開
                navMeshAgent.isStopped = false;
                anime.SetBool("walk", false);
            }
            // プレイヤーの位置を目標地点に設定
            navMeshAgent.SetDestination(player.transform.position);
        }
        else //プレイヤーの検知外
        {
            // プレイヤーが検知範囲外なら移動を停止
            navMeshAgent.isStopped = true;
        }
    }

    IEnumerator Attack()
    {
        audioSource.PlayOneShot(se_Shot);

        isAttack = true; //攻撃フラグをON
        lockOn = false; //ロックオンを解く

        yield return new WaitForSeconds(1.0f); //1秒まってプレイヤーがロックを振りほどける時間をつくる

        //EnemyBulletの生成
        Quaternion bulletRotation = gate.transform.rotation * Quaternion.Euler(90, 0, 0); // 必要であればコメント解除
        GameObject bulletObj = Instantiate(
            bulletPrefab,
            gate.transform.position,
            bulletRotation
        );

        //生成したBulletのRigidbodyを取得
        Rigidbody rbody = bulletObj.GetComponent<Rigidbody>();

        //前方へ弾を発射する
        rbody.AddForce(gate.transform.forward * bulletSpeed, ForceMode.Impulse);

        yield return new WaitForSeconds(0.5f); //リアクションのつなぎ

        isAttack = false; //攻撃フラグをOFF
        lockOn = true; //ロックオン
        timer = 0; //時間経過をリセット

    }

    //接触したら
    private void OnTriggerEnter(Collider other)
    {
        //プレイヤーの攻撃に当たったら
        if (other.gameObject.CompareTag("PlayerBullet") || other.gameObject.CompareTag("PlayerSword"))
        {
            //ダメージ中なら何もしない
            if (isDamage) return;

            audioSource.PlayOneShot(se_Damage);

            //接近攻撃なら
            if (other.gameObject.CompareTag("PlayerSword"))
            {
                enemyHP -= 3; //敵のHPを2つマイナス
            }
            else
            {
                enemyHP--; //敵のHPをマイナス
            }

            isDamage = true; //ダメージ中フラグ

            //HPがなくなったら削除
            if (enemyHP <= 0)
            {
                audioSource.PlayOneShot(se_Explosion);

                anime.SetTrigger("die");
                //爆発エフェクトの生成
                Instantiate(
                    flamePrefab,
                    transform.position,
                    Quaternion.Euler(-90,0,0)
                    );

                //リストから先頭のEnemy情報を削除
                gameMgr.GetComponent<GameManager>().enemyList.RemoveAt(0);
                Debug.Log("残り敵：" + gameMgr.GetComponent<GameManager>().enemyList.Count);


                Destroy(gameObject,1.0f); //時オブジェクトの削除
            }

            //ダメージリセット
            StartCoroutine(DamageReset());
        }
    }

    //ダメージリセットのコルーチン
    IEnumerator DamageReset()
    {
        yield return new WaitForSeconds(1.0f); // 点滅時間

        isDamage = false; //ダメージ中の解除
        body.SetActive(true); //明確に姿を表示
    }

    //点滅メソッド
    void Blinking()
    {
        float val = Mathf.Sin(Time.time * 50);
        if (val > 0) body.SetActive(true);
        else body.SetActive(false);
    }

    // ギズモで範囲を表示（デバッグ用）
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(gate.transform.position, 0.2f); // FirePointの位置を小さく表示
    }
}