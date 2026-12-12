using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

public class ResultsUI : MonoBehaviour
{
    public GameObject finishPanel;
    public GameObject statsPanel;

    public TMP_Text statsText;

    private RunStats runStats;
    private IceCondition iceCondition;

    void Update()
    {
        // Xbox B / PlayStation Circle
        if (statsPanel != null &&
            statsPanel.activeSelf &&
            Gamepad.current != null &&
            Gamepad.current.buttonEast.wasPressedThisFrame)
        {
            ShowSummary();
        }

        // Keyboard Escape also returns from Stats
        if (statsPanel != null &&
            statsPanel.activeSelf &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ShowSummary();
        }
    }

    public void PrepareStats(
        RunStats stats,
        IceCondition ice)
    {
        runStats = stats;
        iceCondition = ice;

        UpdateStatsText();
    }

    void UpdateStatsText()
    {
        if (runStats == null ||
            iceCondition == null ||
            statsText == null)
            return;

        float maxIce = iceCondition.maxIce;
        float totalIceLost = Mathf.Max(0f, maxIce - iceCondition.currentIce);
        int remaining = Mathf.RoundToInt(Mathf.Clamp(
            iceCondition.GetIcePercentage(), 0f, 100f));

        int tenths = Mathf.Max(0, Mathf.RoundToInt(runStats.runTime * 10f));
        string deliveryTime = (tenths / 600) + ":" +
            ((tenths / 10) % 60).ToString("00") + "." + (tenths % 10);

        statsText.text =
            "<align=center><size=66><color=#FFFFFF>" + remaining + "%</color></size>\n" +
            "<size=23><color=#B9CDDD>ICE REMAINING</color></size>\n\n" +
            "<align=left><size=26>" +
            StatRow("DELIVERY TIME", deliveryTime, "#FFFFFF") + "\n" +
            StatRow("TOTAL ICE LOST", IcePercent(totalIceLost, maxIce), "#FFFFFF") + "\n\n" +
            "</size>" +
            "<align=center><size=28><color=#72DCFF>ICE LOSS BREAKDOWN</color></size>\n" +
            "<align=left><size=26>" +
            StatRow("MELTING", IcePercent(runStats.meltDamage, maxIce), "#72DCFF") + "\n" +
            StatRow("HAMMER DAMAGE", IcePercent(runStats.hammerDamage, maxIce), "#FF8585") + "\n" +
            StatRow("LANDING DAMAGE", IcePercent(runStats.landingDamage, maxIce), "#FF8585") + "\n" +
            StatRow("SPIKE DAMAGE", IcePercent(runStats.spikeDamage, maxIce), "#FF8585") + "\n\n" +
            StatRow("HAMMER HITS", runStats.hammerHits.ToString(), "#FFFFFF") + "\n" +
            StatRow("SPIKE HITS", runStats.spikeHits.ToString(), "#FFFFFF") + "\n" +
            StatRow("HARDEST LANDING", runStats.hardestLanding.ToString("F2") + " m/s", "#FFFFFF") +
            "</size>";
    }

    private static string IcePercent(float amount, float maxIce)
    {
        float percent = maxIce > 0f ? Mathf.Max(0f, amount / maxIce * 100f) : 0f;
        if (percent > 0f && percent < 0.1f)
            return "<noparse><0.1%</noparse>";
        return percent.ToString("0.#") + "%";
    }

    private static string StatRow(string label, string value, string valueColor)
    {
        return "<color=#D4DFE9>" + label + "</color>" +
               "<pos=72%><color=" + valueColor + ">" + value + "</color>";
    }

    public void ShowStats()
    {
        finishPanel.SetActive(false);
        statsPanel.SetActive(true);
    }

    public void ShowSummary()
    {
        statsPanel.SetActive(false);
        finishPanel.SetActive(true);
    }
}