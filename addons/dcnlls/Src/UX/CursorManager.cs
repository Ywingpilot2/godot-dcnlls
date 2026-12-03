using System.Linq;
using DCNLLS.Developer;
using Godot;
using Godot.Collections;

namespace DCNLLS.UX;

public partial class CursorManager : Node
{
    public static CursorManager Instance { get; private set; }
	
	private readonly Array<Node> _freeRequests = new Array<Node>();
	public static bool CaptureMouse { get; private set; }
	public static bool MouseCaptured { get; private set; }

	#region Logic

	public override void _Ready()
	{
		Instance = this;
		
		DeveloperConsole.RegisterCommand("RequestCaptureMouse", Callable.From(RequestCaptureMouse), this);
		DeveloperConsole.RegisterCommand("RequestFreeMouse", Callable.From(RequestFreeMouseCmd), this);
	}

	private void RequestCaptureMouseCmd()
	{
		RequestCaptureMouse();
	}

	private void RequestFreeMouseCmd()
	{
		RequestFreeMouse(this);
	}

	#endregion
	
	/// <summary>
	/// Requests that you would like the mouse to be free
	/// </summary>
	/// <param name="requester">You, the node which is requesting the mouse to be free</param>
	public static void RequestFreeMouse(Node requester)
	{
		if (Instance._freeRequests.Contains(requester))
			return;
		
		Instance._freeRequests.Add(requester);
		requester.TreeExiting += () => { Instance._freeRequests.Remove(requester); };
	}

	/// <summary>
	/// Informs the cursor manager that you no longer wish to have the mouse free
	/// </summary>
	/// <param name="requester"></param>
	/// <remarks>As long as more than one node requests the mouse to be free, the mouse will be freed. This means even if you remove your vote for the mouse to be freed, it might not be freed for some time.</remarks>
	/// <seealso cref="RequestFreeMouse"/>
	/// <seealso cref="ForceFreeMouse"/>
	public static void StopFreeRequest(Node requester)
	{
		Instance._freeRequests.Remove(requester);
	}
	
	/// <summary>
	/// Informs the cursor manager that the mouse can be captured by the game window
	/// </summary>
	public static void RequestCaptureMouse()
	{
		CaptureMouse = true;
		Instance.ProcessMouseCapture();
	}

	/// <summary>
	/// Informs the cursor manager that the mouse should no longer be captured by the game window
	/// </summary>
	public static void StopCaptureMouse()
	{
		CaptureMouse = false;
	}
	
	public static bool IsRequestingFreedom(Node requester)
	{
		return Instance._freeRequests.Contains(requester);
	}

	public override void _Process(double delta)
	{
		ProcessMouseCapture();
	}

	private int _callCount;
	private void ProcessMouseCapture()
	{
		if (_freeRequests.Count == 0 && CaptureMouse)
		{
			MouseCaptured = true;
			Input.MouseMode = Input.MouseModeEnum.Captured;
		}
		else
		{
			MouseCaptured = false;
			Input.MouseMode = Input.MouseModeEnum.Visible;

			if (_callCount == 5)
			{
				_callCount = -1;
				foreach (Node freeRequest in _freeRequests.ToList())
				{
					if (!IsInstanceValid(freeRequest) || !freeRequest.IsInsideTree())
						_freeRequests.Remove(freeRequest);
				}
			}
			
			_callCount++;
		}
	}

	public override void _Notification(int what)
	{
		if (what == NotificationPredelete)
			Input.MouseMode = Input.MouseModeEnum.Visible;
		else if (what == NotificationApplicationFocusIn)
			_freeRequests.Remove(this);
		else if (what == NotificationApplicationFocusOut)
			_freeRequests.Add(this);
	}
}