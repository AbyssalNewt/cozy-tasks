using Godot;
using System;
using System.Linq;
namespace Cozytasks.Scripts;
public partial class TaskListView : Control
{
	[Export] private PackedScene _taskRowScene = null!;
	
	// Drag your VBoxContainer node here in the Godot Inspector
	[Export] private VBoxContainer _listContainer = null!;
	[Export] private TaskEdit _taskEditPanel = null!;
	[Export] private TextureButton _addTaskButton = null!;
	[Export] private TextureButton _backButton = null!;

	private DateTime _selectedDate = DateTime.Today;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		// Subscribe to TaskManager updates
		if (TaskManager.Instance != null)
		{
			TaskManager.Instance.TasksUpdated += RefreshList;
		}
		_taskEditPanel.Visible = false;
		_addTaskButton.Pressed += OnAddTaskPressed;
		_backButton.Pressed += OnBackPressed;
		RefreshList();
	}
	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
	public void SetDate(DateTime date)
	{
		_selectedDate = date.Date;
		RefreshList();
	}
	private void AddCategorySection(string headingText, System.Collections.Generic.IEnumerable<TaskDefinition> items)
	{
		var list = items.ToList();
		if (list.Count == 0) return;

		Label header = new Label
		{
			Text = headingText
		};
		_listContainer.AddChild(header);

		foreach (var def in list)
		{
			GD.Print($"Instantiating row for task definition: {def.Title}");
			TaskRow row = _taskRowScene.Instantiate<TaskRow>();
			_listContainer.AddChild(row);
			row.Setup(def);
			row.EditRequested += OnRowEditRequested;
		}
	}
	public void RefreshList()
	{
		foreach (Node child in _listContainer.GetChildren())
		{
			if (child is HBoxContainer)
			{
				continue;
			}
			child.QueueFree();
		}

		if (TaskManager.Instance == null) return;

		var definitions = TaskManager.Instance.GetAllDefinitions().Values.ToList();

		AddCategorySection("Unscheduled", definitions.Where(d => d.Rule == null).ToList());
		AddCategorySection("Scheduled (Active)", definitions.Where(d => d.Rule != null && (!d.Rule.EndDate.HasValue || d.Rule.EndDate.Value > DateTime.Now)).ToList());
		AddCategorySection("Scheduled (Ended)", definitions.Where(d => d.Rule != null && d.Rule.EndDate.HasValue && d.Rule.EndDate.Value <= DateTime.Now).ToList());

		ResizeParent();
	}
	private void ResizeParent()
	{
		float contentWidth = _listContainer.GetCombinedMinimumSize().X + 32f;
		if (GetParent() is Control drawer)
		{
			drawer.CustomMinimumSize = new Vector2(Mathf.Max(contentWidth, 240f), drawer.CustomMinimumSize.Y);
			drawer.Size = new Vector2(Mathf.Max(contentWidth, 240f), drawer.Size.Y);
		}		
	}
	private void OnRowEditRequested(String idString)
	{
		GD.Print("Opening Edit Panel");
		if (Guid.TryParse(idString, out Guid definitionId))
		{
			_taskEditPanel.Visible = true;
			_taskEditPanel.Setup(TaskManager.Instance.GetAllDefinitions()[definitionId]);
		}
	}
	private void OnAddTaskPressed()
	{
		GD.Print("Opening Task Edit Panel for new task");
		_taskEditPanel.Visible = true;
		_taskEditPanel.Setup(null);
	}
	private void OnBackPressed()
	{
		if (GetParent() is Control parent)
		{
			parent.Visible = false;
			parent.MouseFilter = MouseFilterEnum.Ignore;
		}
	}
	public override void _ExitTree()
	{
		if (TaskManager.Instance != null)
		{
			TaskManager.Instance.TasksUpdated -= RefreshList;
		}
		_addTaskButton.Pressed -= OnAddTaskPressed;
	}
}
