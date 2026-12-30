using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MotionController : MonoBehaviour{
	public enum UpdateMethod{Update,LateUpdate,FixedUpdate}

	[Header("General Settings")]
	public UpdateMethod updateMethod=UpdateMethod.LateUpdate;

	[Header("Movement Sway Motion")]
	public bool moveSway=false;

	[Space][Header("Move X")]
	public bool moveX=true;
	public bool inverseMoveX=false;
	[Range(0,1)]public float maxMoveX=0.05f;
	[Range(0,1)]public float moveAmountX=0.05f;
	[Range(0,20)]public float smoothMoveX=6.0f;

	[Space][Header("Move Y")]
	public bool moveY=true;
	public bool inverseMoveY=false;
	[Range(0,1)]public float maxMoveY=0.05f;
	[Range(0,1)]public float moveAmountY=0.05f;
	[Range(0,20)]public float smoothMoveY=6.0f;

	[Space][Header("Tilt Sway Motion")]
	public bool tiltSway=true;
	public bool calculateCharacterMovement=true;

	[Space][Header("X Rotation")]
	public bool rotationX=true;
	public bool inverseRotationX=false;
	[Range(0,100)]public float maxXrotation=5.0f;
	[Range(0,100)]public float rotationAmountX=5.0f;
	[Range(0,20)]public float smoothRotationX=4.0f;

	[Space][Header("Y Rotation")]
	public bool rotationY=true;
	public bool inverseRotationY=false;
	[Range(0,100)]public float maxYrotation=10.0f;
	[Range(0,100)]public float rotationAmountY=5.0f;
	[Range(0,20)]public float smoothRotationY=4.0f;

	[Space][Header("Z Rotation")]
	public bool rotationZ=true;
	public bool inverseRotationZ=false;
	[Range(0,100)]public float maxZrotation=10.0f;
	[Range(0,100)]public float rotationAmountZ=5.0f;
	[Range(0,20)]public float smoothRotationZ=4.0f;

	private Vector3 initialPos;
	private Quaternion initialRot;
	private float inputX;
	private float inputY;
	private float initialSmoothMoveX;
	private float initialSmoothMoveY;
	private float initialMaxMoveX;
	private float initialMaxMoveY;
	private float initialSmoothRotX;
	private float initialSmoothRotY;
	private float initialSmoothRotZ;
	private float initialMaxX;
	private float initialMaxY;
	private float initialMaxZ;
	private Vector3 currentTilt;
	bool motionTrigger=true;

	void Start(){
		initialPos=transform.localPosition;
		initialRot=transform.localRotation;

		// Initial values of movement sway settings
		initialSmoothMoveX=smoothMoveX;
		initialSmoothMoveY=smoothMoveY;
		initialMaxMoveX=maxMoveX;
		initialMaxMoveY=maxMoveY;

		// Initial values of motion settings
		initialSmoothRotX=smoothRotationX;
		initialSmoothRotY=smoothRotationY;
		initialSmoothRotZ=smoothRotationZ;
		initialMaxX=maxXrotation;
		initialMaxY=maxYrotation;
		initialMaxZ=maxZrotation;
		currentTilt=Vector3.zero;
	}

	void Update(){
		if(updateMethod==UpdateMethod.Update)UpdateMotion();
	}

	void LateUpdate(){
		if(updateMethod==UpdateMethod.LateUpdate)UpdateMotion();
	}

	void FixedUpdate(){
		if(updateMethod==UpdateMethod.FixedUpdate)UpdateMotion();
	}

	// Shared motion update logic
	void UpdateMotion(){
		CalculateInput();

		if(calculateCharacterMovement)CalculateCharacterMove();

		if(motionTrigger){
			if(moveSway)MoveSway();
			if(tiltSway)TitlSway();
		}
	}

	// Calculating input logic
	void CalculateInput(){
		inputX=Input.GetAxis("Mouse X");
		inputY=Input.GetAxis("Mouse Y");
	}

	//// Calculating character movement logic if enabled
	//void CalculateCharacterMove()
	//{
	//	// Preserve the existing character movement settings hook.
	//	// Add custom movement-dependent values here if needed.
	//
	//	smoothMoveX = initialSmoothMoveX;
	//	smoothMoveY = initialSmoothMoveY;
	//
	//	maxMoveX = initialMaxMoveX;
	//	maxMoveY = initialMaxMoveY;
	//
	//	smoothRotationX = initialSmoothRotX;
	//	smoothRotationY = initialSmoothRotY;
	//	smoothRotationZ = initialSmoothRotZ;
	//
	//	maxXrotation = initialMaxX;
	//	maxYrotation = initialMaxY;
	//	maxZrotation = initialMaxZ;
	//}

	// Calculating character movement logic if enabled
	void CalculateCharacterMove(){
		// Preserve the existing character movement settings hook.
		// Add custom movement-dependent values here if needed.

		if(updateMethod!=UpdateMethod.Update){
			smoothMoveX=initialSmoothMoveX;
			smoothMoveY=initialSmoothMoveY;
			maxMoveX=initialMaxMoveX;
			maxMoveY=initialMaxMoveY;
			smoothRotationX=initialSmoothRotX;
			smoothRotationY=initialSmoothRotY;
			smoothRotationZ=initialSmoothRotZ;
			maxXrotation=initialMaxX;
			maxYrotation=initialMaxY;
			maxZrotation=initialMaxZ;
		}
	}

	// Move sway logic with independent axis smoothing
	void MoveSway(){
		float targetX=moveX?Mathf.Clamp(inputX*moveAmountX,-maxMoveX,maxMoveX):0f;
		float targetY=moveY?Mathf.Clamp(inputY*moveAmountY,-maxMoveY,maxMoveY):0f;

		if(inverseMoveX)targetX=-targetX;
		if(inverseMoveY)targetY=-targetY;

		float deltaTime=Time.deltaTime;
		float smoothX=1f-Mathf.Exp(-smoothMoveX*deltaTime);
		float smoothY=1f-Mathf.Exp(-smoothMoveY*deltaTime);
		Vector3 targetPos=initialPos+new Vector3(targetX,targetY,0f);
		Vector3 currentPos=transform.localPosition;

		currentPos.x=Mathf.Lerp(currentPos.x,targetPos.x,smoothX);
		currentPos.y=Mathf.Lerp(currentPos.y,targetPos.y,smoothY);
		currentPos.z=initialPos.z;
		transform.localPosition=currentPos;
	}

	// Tilt sway logic with independent axis smoothing
	void TitlSway(){
		float tiltX=Mathf.Clamp(inputX*rotationAmountY,-maxYrotation,maxYrotation);
		float tiltY=Mathf.Clamp(inputY*rotationAmountX,-maxXrotation,maxXrotation);
		float tiltZ=Mathf.Clamp(inputX*rotationAmountZ,-maxZrotation,maxZrotation);

		float targetX=rotationX?(inverseRotationX?tiltY:-tiltY):0f;
		float targetY=rotationY?(inverseRotationY?-tiltX:tiltX):0f;
		float targetZ=rotationZ?(inverseRotationZ?-tiltZ:tiltZ):0f;

		float deltaTime=Time.deltaTime;
		float smoothX=1f-Mathf.Exp(-smoothRotationX*deltaTime);
		float smoothY=1f-Mathf.Exp(-smoothRotationY*deltaTime);
		float smoothZ=1f-Mathf.Exp(-smoothRotationZ*deltaTime);

		currentTilt.x=Mathf.Lerp(currentTilt.x,targetX,smoothX);
		currentTilt.y=Mathf.Lerp(currentTilt.y,targetY,smoothY);
		currentTilt.z=Mathf.Lerp(currentTilt.z,targetZ,smoothZ);

		Quaternion finalRotation=Quaternion.Euler(currentTilt);
		transform.localRotation=finalRotation*initialRot;
	}

	// ─────────────────────────────────────────────────────────────
	//  Public UI Hooks
	//  Wire these up to Unity UI Button OnClick() events.
	// ─────────────────────────────────────────────────────────────

	/// <summary>
	/// Enable or disable the movement sway.
	/// Hook a UI Toggle's OnValueChanged, or a Button via a wrapper.
	/// </summary>
	public void SetMoveSway(bool value){
		moveSway=value;
	}

	/// <summary>
	/// Enable or disable the tilt sway.
	/// Hook a UI Toggle's OnValueChanged, or a Button via a wrapper.
	/// </summary>
	public void SetTiltSway(bool value){
		tiltSway=value;
	}

	/// <summary>Flips movement sway on/off. Perfect for a Button OnClick.</summary>
	public void ToggleMoveSway(){
		moveSway=!moveSway;
	}

	/// <summary>Flips tilt sway on/off. Perfect for a Button OnClick.</summary>
	public void ToggleTiltSway(){
		tiltSway=!tiltSway;
	}
}
