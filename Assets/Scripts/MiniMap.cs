using UnityEngine;

public class MiniMap : MonoBehaviour
{
    [SerializeField] private GameObject miniMap;
    [SerializeField] private Camera miniMapCam;
    [SerializeField] private StatesController states;

    private MiniMapState state = MiniMapState.Closed;

    private enum MiniMapState
    {
        Closed,
        Compact,
        Expanded
    }

    private void Update()
    {
        if (states == null || !states.miniMap)
        {
            return;
        }

        if (!Input.GetKeyDown(KeyCode.M))
        {
            return;
        }

        switch (state)
        {
            case MiniMapState.Closed:
                if (miniMapCam != null)
                {
                    miniMapCam.orthographicSize = 25f;
                }

                if (miniMap != null)
                {
                    miniMap.SetActive(true);
                }

                state = MiniMapState.Compact;
                break;

            case MiniMapState.Compact:
                if (miniMapCam != null)
                {
                    miniMapCam.orthographicSize = 50f;
                }

                state = MiniMapState.Expanded;
                break;

            case MiniMapState.Expanded:
                if (miniMap != null)
                {
                    miniMap.SetActive(false);
                }

                state = MiniMapState.Closed;
                break;
        }
    }
}
