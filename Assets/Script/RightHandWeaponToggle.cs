using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Mengatur tampilan tangan kanan pada XR Rig:
/// - Jika sedang memegang pistol -> tampilkan model pistol, sembunyikan model controller.
/// - Jika tidak memegang pistol -> tampilkan model controller, sembunyikan pistol.
///
/// Pasang script ini di GameObject "Right Controller" (child dari Camera Offset),
/// atau di GameObject manapun yang menjadi parent dari kedua object (pistol & controller model).
/// </summary>
public class RightHandWeaponToggle : MonoBehaviour
{
    [Header("Referensi Object")]
    [Tooltip("GameObject model pistol yang ada di tangan kanan")]
    [SerializeField] private GameObject pistolObject;

    [Tooltip("GameObject model controller (XR Controller visual/mesh) tangan kanan")]
    [SerializeField] private GameObject controllerModelObject;

    [Header("Input (Opsional)")]
    [Tooltip("Aktifkan jika ingin toggle pistol lewat tombol controller (misal Y/B/Primary Button)")]
    [SerializeField] private bool useInputToggle = false;

    [Tooltip("Input Action untuk toggle. Bind ke tombol yang diinginkan lewat Input Actions asset")]
    [SerializeField] private InputActionReference toggleAction;

    [Tooltip("Tombol Keyboard untuk men-toggle senjata (ala Point Blank). Kosongkan (None) jika tidak dipakai.")]
    [SerializeField] private KeyCode keyboardToggleKey = KeyCode.Alpha1;

    [Header("Status")]
    [Tooltip("Centang jika pistol sedang dipegang. Bisa diatur lewat kode/event lain juga.")]
    [SerializeField] private bool isHoldingPistol = false;

    private void OnEnable()
    {
        // Set tampilan awal sesuai status saat script aktif
        UpdateVisual();

        if (useInputToggle && toggleAction != null)
        {
            toggleAction.action.performed += OnToggleInput;
            toggleAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (useInputToggle && toggleAction != null)
        {
            toggleAction.action.performed -= OnToggleInput;
            toggleAction.action.Disable();
        }
    }

    private void OnToggleInput(InputAction.CallbackContext context)
    {
        TogglePistol();
    }

    private void Update()
    {
        // Fitur ala Point Blank: Tekan tombol keyboard (contoh: angka '1' atau 'Q') untuk toggle (equip/holster)
        if (keyboardToggleKey != KeyCode.None && Input.GetKeyDown(keyboardToggleKey))
        {
            TogglePistol();
        }
    }

    /// <summary>
    /// Membalik status memegang pistol (on/off).
    /// Panggil method ini dari tombol UI, event grab/release, dsb.
    /// </summary>
    public void TogglePistol()
    {
        SetHoldingPistol(!isHoldingPistol);
    }

    /// <summary>
    /// Set status memegang pistol secara eksplisit.
    /// Cocok dipanggil dari event XR Grab Interactable (OnSelectEntered / OnSelectExited).
    /// </summary>
    /// <param name="holding">true = pegang pistol, false = tampilkan controller biasa</param>
    public void SetHoldingPistol(bool holding)
    {
        isHoldingPistol = holding;
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (pistolObject != null)
            pistolObject.SetActive(isHoldingPistol);

        if (controllerModelObject != null)
            controllerModelObject.SetActive(!isHoldingPistol);
    }
}
