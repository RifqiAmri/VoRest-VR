using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerGravity : MonoBehaviour
{
    [Header("Gravity & Physics")]
    [Tooltip("Kekuatan gravitasi yang menarik pemain ke tanah.")]
    public float gravity = -9.81f;
    
    [Tooltip("Layer tanah atau objek agar bisa dideteksi sebagai pijakan.")]
    public LayerMask groundLayer = ~0;
    
    [Tooltip("Toleransi tambahan tinggi kapsul di atas kepala (supaya tidak mudah tembus atap).")]
    public float additionalHeight = 0.1f;

    [Header("VR Setup")]
    [Tooltip("Kamera utama VR (Headset). Jika kosong, script akan mencari MainCamera secara otomatis.")]
    public Transform headCamera;
    
    [Tooltip("Parent dari Head Camera (biasanya bernama 'Camera Offset'). Jika kosong, otomatis dicari.")]
    public Transform cameraOffset;

    private CharacterController characterController;
    private float verticalVelocity;

    void Start()
    {
        characterController = GetComponent<CharacterController>();

        if (headCamera == null)
        {
            if (Camera.main != null)
                headCamera = Camera.main.transform;
            else
                Debug.LogWarning("PlayerGravity: Main Camera (Headset) tidak ditemukan!");
        }
        
        if (cameraOffset == null && headCamera != null)
        {
            cameraOffset = headCamera.parent;
        }
    }

    void FixedUpdate()
    {
        // 1. Sinkronisasi Kapsul dengan Posisi Kepala secara Fisik (Mencegah nembus tembok)
        SyncCapsuleWithHead();

        // 2. Cek apakah menyentuh tanah menggunakan SphereCast
        bool isGrounded = CheckGrounded();

        if (isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -2f;
        }
        else
        {
            verticalVelocity += gravity * Time.fixedDeltaTime;
        }

        // 3. Terapkan pergerakan ke bawah (hanya gravitasi)
        Vector3 moveVector = new Vector3(0, verticalVelocity, 0);
        characterController.Move(moveVector * Time.fixedDeltaTime);
    }

    private void SyncCapsuleWithHead()
    {
        if (headCamera == null || cameraOffset == null) return;

        // Dapatkan posisi kepala relatif terhadap Rig (Pemain)
        Vector3 localHeadPos = transform.InverseTransformPoint(headCamera.position);

        // Update tinggi kapsul agar mengikuti saat pemain menunduk atau berdiri
        float headHeight = Mathf.Clamp(localHeadPos.y, 0.5f, 2.5f);
        characterController.height = headHeight + additionalHeight;
        
        // Pusatkan Y kapsul di tengah, tapi biarkan X dan Z selalu 0 (Kapsul tidak boleh digeser dari porosnya)
        Vector3 newCenter = Vector3.zero;
        newCenter.y = characterController.height / 2f + characterController.skinWidth;
        characterController.center = newCenter;

        // Hitung seberapa jauh kepala bergerak (secara horizontal) dari pusat kapsul
        Vector3 headOffsetXZ = new Vector3(localHeadPos.x, 0, localHeadPos.z);
        
        if (headOffsetXZ.sqrMagnitude > 0.001f)
        {
            // Ubah jarak lokal tadi menjadi arah di dunia (World Space)
            Vector3 worldMove = transform.TransformDirection(headOffsetXZ);
            
            // Pindahkan RIG secara FISIK menabrak dunia (ini yang mencegah tembus tembok!)
            characterController.Move(worldMove);
            
            // Karena RIG ikut maju, kita harus memundurkan Camera Offset 
            // agar kepala pemain tidak bergeser dua kali (kecuali dia mentok tembok)
            cameraOffset.position -= worldMove;
        }
    }

    private bool CheckGrounded()
    {
        // SphereCast ke bawah untuk deteksi tanah dengan presisi tinggi
        Vector3 rayStart = transform.TransformPoint(characterController.center);
        float rayLength = (characterController.height / 2f) + 0.1f;
        
        // Cek apakah ada tabrakan di bawah kapsul
        if (Physics.SphereCast(rayStart, characterController.radius, Vector3.down, out RaycastHit hit, rayLength, groundLayer, QueryTriggerInteraction.Ignore))
        {
            return true;
        }
        
        return characterController.isGrounded;
    }
}
