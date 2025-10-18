using UnityEngine;
using System.Collections; // コルーチンのために必要

public class PlayerController : MonoBehaviour
{
    //CharactorControllerコンポーネント
    CharacterController controller;

    public float moveSpeed = 5.0f; //移動スピード
    public float jumpForce = 8.0f; //ジャンプパワー
    public float gravity = 20.0f; //重力

    Vector3 moveDirection = Vector3.zero; //移動成分

    public GameObject body;　//点滅対象
    bool isDamage; //ダメージフラグ

    AudioSource audioSource;

    public AudioClip se_Walk;
    public AudioClip se_Damage;
    public AudioClip se_Explosion;
    public AudioClip se_Jump;

    //足音判定
    float footstepInterval = 0.6f; //足音間隔
    float footstepTimer; //時間計測

    void Start()
    {
        //CharactorControllerの取得
        controller = GetComponent<CharacterController>();

        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        //ゲーム状態がプレイ中またはゲームクリア中でなければ何もしない
        if (!((GameManager.gameState == GameState.playing) || (GameManager.gameState == GameState.gameclear))) return;

        // ダメージ中の点滅処理
        if (isDamage)
        {
            Blinking();
        }

        //地面の上にいる場合
        if (controller.isGrounded)
        {

            //　水平入力
            if (Input.GetAxisRaw("Horizontal") != 0)
            {
                moveDirection.x = Input.GetAxisRaw("Horizontal") * moveSpeed;
            }
            else
            {
                moveDirection.x = 0;
            }

            // 垂直入力
            if (Input.GetAxisRaw("Vertical") != 0)
            {
                moveDirection.z = Input.GetAxisRaw("Vertical") * moveSpeed;
            }
            else
            {
                moveDirection.z = 0;
            }

            // ジャンプ入力
            if (Input.GetKeyDown(KeyCode.Space))
            {
                moveDirection.y = jumpForce;
                audioSource.PlayOneShot(se_Jump);
            }
        }

        //重力を加算
        moveDirection.y -= gravity * Time.deltaTime;

        // 移動実行
        Vector3 globalDirection = transform.TransformDirection(moveDirection);
        controller.Move(globalDirection * Time.deltaTime);

        //地面についていればy成分は0
        if (controller.isGrounded) moveDirection.y = 0;

        //足音
        HandleFootsteps();
    }

    //接触したら
    private void OnTriggerEnter(Collider other)
    {
        //敵本体か、敵の弾に当たったら
        if (other.gameObject.CompareTag("Enemy") || other.gameObject.CompareTag("EnemyBullet") || other.gameObject.CompareTag("Barrier"))
        {
            //ダメージ中なら何もしない
            if (isDamage) return;
            
            isDamage = true; //ダメージ中
            GameManager.playerHP--; //プレイヤーHP現象
            audioSource.PlayOneShot(se_Damage);

            if (GameManager.playerHP <= 0) //プレイヤーHPがなくなったら
            {
                audioSource.PlayOneShot(se_Explosion);

                //ゲームオーバーへ
                GameManager.gameState = GameState.gameover;
                Destroy(gameObject, 1.0f);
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

    //足音
    void HandleFootsteps()
    {
        //プレイヤーが動いていれば
        if (moveDirection.x != 0 || moveDirection.z != 0)
        {
            footstepTimer += Time.deltaTime; //時間計測

            if (footstepTimer >= footstepInterval) //インターバルチェック
            {
                audioSource.PlayOneShot(se_Walk);
                footstepTimer = 0;
            }
        }
        else //動いていなければ時間計測リセット
        {
            footstepTimer = 0f;
        }
    }
}