using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD Zona 5. Semua referensi diisi otomatis oleh Zone5SceneBuilder.
// Bar memakai anchor (bukan Image.fillAmount) sehingga tidak butuh sprite khusus.
public class Zone5Hud : MonoBehaviour
{
    [Header("Pemain")]
    public RectTransform hpFill;
    public TMP_Text hpText;
    public TMP_Text fragmentText;

    [Header("Misi / pesan")]
    public TMP_Text objectiveText;
    public TMP_Text messageText;
    public GameObject goArrow;

    [Header("Bos")]
    public GameObject bossPanel;
    public RectTransform bossFill;
    public TMP_Text bossNameText;
    public TMP_Text bossPhaseText;

    [Header("Senjata & Dodge")]
    public Image[] weaponSlotBg;          // urutan: Pulse, Pierce, Arc
    public TMP_Text[] weaponSlotText;
    public RectTransform dodgeFill;
    public TMP_Text controlsText;
    public TMP_Text bossWeaknessText;

    [Header("Game Over")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;
    public Button retryButton;
    public Button gameOverMenuButton;

    [Header("Zona selesai")]
    public GameObject clearPanel;
    public TMP_Text clearText;
    public Button clearRetryButton;
    public Button clearMenuButton;
    public Button clearNextButton;          // hanya tampil jika masih ada zona berikutnya

    private Coroutine messageRoutine;
    private Coroutine arrowRoutine;
    private Coroutine controlsRoutine;

    private void Awake()
    {
        if (messageText != null) messageText.gameObject.SetActive(false);
        if (goArrow != null) goArrow.SetActive(false);
        if (bossPanel != null) bossPanel.SetActive(false);
        if (controlsText != null) controlsText.gameObject.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (clearPanel != null) clearPanel.SetActive(false);
    }

    public void SetPlayerHealth(int current, int max)
    {
        if (hpFill != null)
        {
            float ratio = max > 0 ? Mathf.Clamp01(current / (float)max) : 0f;
            hpFill.anchorMax = new Vector2(ratio, 1f);
        }
        if (hpText != null) hpText.text = current + " / " + max;
    }

    public void SetFragments(int amount)
    {
        if (fragmentText != null) fragmentText.text = "ECHO FRAGMENTS  " + amount;
    }

    public void SetObjective(string text)
    {
        if (objectiveText != null) objectiveText.text = text;
    }

    public void ShowMessage(string text, float seconds, Color color)
    {
        if (messageText == null) return;

        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text, seconds, color));
    }

    private IEnumerator MessageRoutine(string text, float seconds, Color color)
    {
        messageText.text = text;
        messageText.color = color;
        messageText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(seconds);
        messageText.gameObject.SetActive(false);
    }

    // Panah "GO" berkedip setelah satu pertempuran selesai
    public void ShowGoArrow(float seconds)
    {
        if (goArrow == null) return;

        if (arrowRoutine != null) StopCoroutine(arrowRoutine);
        arrowRoutine = StartCoroutine(ArrowRoutine(seconds));
    }

    private IEnumerator ArrowRoutine(float seconds)
    {
        goArrow.SetActive(true);
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            goArrow.SetActive(Mathf.FloorToInt(t * 3f) % 2 == 0);
            yield return null;
        }
        goArrow.SetActive(false);
    }

    // Slot mode senjata di kiri bawah: yang aktif menyala sesuai warna mode
    public void SetWeapon(WeaponMode mode)
    {
        if (weaponSlotBg == null || weaponSlotText == null) return;

        for (int i = 0; i < weaponSlotBg.Length; i++)
        {
            bool selected = i == (int)mode;
            Color c = WeaponModeInfo.ColorOf((WeaponMode)i);

            if (weaponSlotBg[i] != null)
            {
                weaponSlotBg[i].color = selected
                    ? new Color(c.r, c.g, c.b, 0.6f)
                    : new Color(0.07f, 0.24f, 0.27f, 0.8f);
            }
            if (i < weaponSlotText.Length && weaponSlotText[i] != null)
            {
                weaponSlotText[i].color = selected ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            }
        }
    }

    // 0 = baru dipakai, 1 = siap
    public void SetDodge(float readyRatio)
    {
        if (dodgeFill != null) dodgeFill.anchorMax = new Vector2(Mathf.Clamp01(readyRatio), 1f);
    }

    public void ShowControls(float seconds)
    {
        if (controlsText == null) return;

        if (controlsRoutine != null) StopCoroutine(controlsRoutine);
        controlsRoutine = StartCoroutine(ControlsRoutine(seconds));
    }

    private IEnumerator ControlsRoutine(float seconds)
    {
        controlsText.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(seconds);
        controlsText.gameObject.SetActive(false);
    }

    public void SetBossWeakness(WeaponMode mode)
    {
        if (bossWeaknessText == null) return;

        bossWeaknessText.text = "KELEMAHAN: " + WeaponModeInfo.NameOf(mode);
        bossWeaknessText.color = WeaponModeInfo.ColorOf(mode);
    }

    public void ShowBoss(string bossName)
    {
        if (bossPanel == null) return;

        bossPanel.SetActive(true);
        if (bossNameText != null) bossNameText.text = bossName;
        SetBossPhase(1);
        SetBossHealth(1f, 1f);
    }

    public void SetBossHealth(float current, float max)
    {
        if (bossFill != null)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            bossFill.anchorMax = new Vector2(ratio, 1f);
        }
    }

    public void SetBossPhase(int phase)
    {
        if (bossPhaseText != null) bossPhaseText.text = "FASE " + phase + " / 3";
    }

    public void HideBoss()
    {
        if (bossPanel != null) bossPanel.SetActive(false);
    }

    public void ShowGameOver(string reason)
    {
        if (gameOverPanel == null) return;

        if (gameOverText != null) gameOverText.text = reason;
        gameOverPanel.SetActive(true);
    }

    public void ShowZoneClear(string summary, bool hasNextZone)
    {
        if (clearPanel == null) return;

        if (clearText != null) clearText.text = summary;
        if (clearNextButton != null) clearNextButton.gameObject.SetActive(hasNextZone);
        clearPanel.SetActive(true);
    }
}
