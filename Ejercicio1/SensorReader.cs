using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;

public class SensorUIReader : MonoBehaviour
{
  private TextMeshProUGUI outputText;
  private float refreshInterval = 0.2f;

  private ReadOnlyArray<InputDevice> devices;
  private float timer;

  void Start()
  {
    outputText = GetComponentInChildren<TextMeshProUGUI>();
    devices = InputSystem.devices;
    for (int i = 0; i < devices.Count; i++)
    {
      if (devices[i] is Sensor && !devices[i].enabled)
      {
        InputSystem.EnableDevice(devices[i]);
      }
    }
  }

  void Update()
  {
    timer += Time.deltaTime;
    if (timer < refreshInterval) return;
    timer = 0f;

    string texto = $"Dispositivos totales: {devices.Count}\n";
    texto += "--- SENSORES ---\n";

    foreach (InputDevice device in devices)
    {
      if (!(device is Sensor)) continue;
      texto += $"\n[{device.name}] (Activo: {device.enabled})\n";

      foreach (InputControl control in device.allControls)
      {
        if (control is Vector3Control v3)
        {
          Vector3 val = v3.ReadValue();
          texto += $"  {control.name}: ({val.x:F2}, {val.y:F2}, {val.z:F2})\n";
        }
        else if (control is QuaternionControl q)
        {
          Quaternion val = q.ReadValue();
          texto += $"  {control.name}: ({val.x:F2}, {val.y:F2}, {val.z:F2}, {val.w:F2})\n";
        }
        else if (control is AxisControl axis &&
          control.name != "x" && control.name != "y" &&
          control.name != "z" && control.name != "w")
        {
          texto += $"  {control.name}: {axis.ReadValue():F2}\n";
        }
        else if (control is IntegerControl integer)
        {
          texto += $"  {control.name}: {integer.ReadValue()}\n";
        }
      }
    }
    outputText.text = texto;
  }
}