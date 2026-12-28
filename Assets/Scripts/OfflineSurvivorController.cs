using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class OfflineSurvivorController : MonoBehaviour
{
    CharacterController motor;
    Transform cameraPivot;
    float yaw, pitch = 12f;
    bool firstPerson;

    void Start()
    {
        motor = GetComponent<CharacterController>();
        var cam = new GameObject("Solo Player Camera");
        cam.tag = "MainCamera";
        cameraPivot = cam.transform;
        cam.AddComponent<Camera>().fieldOfView = 68f;
        yaw = transform.eulerAngles.y;
        UpdateCamera();
    }

    void Update()
    {
        float h = Input.GetAxisRaw("Horizontal") + WastelandBootstrap.MoveInput.x;
        float v = Input.GetAxisRaw("Vertical") + WastelandBootstrap.MoveInput.y;
        Vector2 move = Vector2.ClampMagnitude(new Vector2(h,v),1f);
        Vector2 lookDelta = WastelandBootstrap.LookInput;
        yaw += Input.GetAxis("Mouse X") * 2.4f + lookDelta.x;
        pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y")*2f - lookDelta.y,-25f,55f);
        WastelandBootstrap.LookInput = Vector2.zero;
        Vector3 forward = Quaternion.Euler(0,yaw,0)*Vector3.forward;
        Vector3 right = Quaternion.Euler(0,yaw,0)*Vector3.right;
        Vector3 velocity = (forward*move.y+right*move.x)*5.2f;
        if (!motor.isGrounded) velocity.y -= 18f*Time.deltaTime; else velocity.y=-1f;
        motor.Move(velocity*Time.deltaTime);
        if (move.sqrMagnitude>.01f) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(forward),12f*Time.deltaTime);
        if (WastelandBootstrap.ToggleView || Input.GetKeyDown(KeyCode.C))
        {
            firstPerson=!firstPerson;
            WastelandBootstrap.ToggleView=false;
        }
        UpdateCamera();
    }

    void UpdateCamera()
    {
        if (!cameraPivot) return;
        Quaternion rotation=Quaternion.Euler(pitch,yaw,0);
        Vector3 target=transform.position+Vector3.up*(firstPerson?1.55f:1.45f);
        cameraPivot.position=target-rotation*Vector3.forward*(firstPerson?.05f:4.2f);
        cameraPivot.rotation=rotation;
    }

    void OnDestroy()
    {
        if (cameraPivot) Destroy(cameraPivot.gameObject);
    }
}