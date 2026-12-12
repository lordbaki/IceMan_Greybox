using UnityEngine;

public class ResultHUDVisibility : MonoBehaviour
{
    public GameObject iceHUD;
    public GameObject finishPanel;
    public GameObject statsPanel;
    public GameObject failurePanel;

    private bool hidingHUD;
    private bool hudWasActive;

    private void LateUpdate()
    {
        if (iceHUD == null)
            return;

        bool showingResults = IsShowing(finishPanel) ||
                              IsShowing(statsPanel) ||
                              IsShowing(failurePanel);

        if (showingResults)
        {
            if (!hidingHUD)
            {
                hudWasActive = iceHUD.activeSelf;
                hidingHUD = true;
            }

            if (iceHUD.activeSelf)
                iceHUD.SetActive(false);
        }
        else if (hidingHUD)
        {
            hidingHUD = false;
            iceHUD.SetActive(hudWasActive);
        }
    }

    private static bool IsShowing(GameObject panel)
    {
        return panel != null && panel.activeInHierarchy;
    }
}
