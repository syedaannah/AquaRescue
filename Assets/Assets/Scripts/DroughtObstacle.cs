using UnityEngine;

// Triggers a drought by reusing WeatherSystem's existing drought multiplier and visuals.
public class DroughtObstacle : Obstacle
{
    protected override void OnActivated()
    {
        WeatherSystem weather = GameManager.Instance != null ? GameManager.Instance.weather : null;
        if (weather == null)
        {
            ForceClear();
            return;
        }

        float dur = Data != null && Data.duration > 0f ? Data.duration : weather.config.weatherDuration;
        weather.TriggerDrought(dur);
    }
}
