using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
namespace Cozytasks.Scripts;
public partial class TaskEdit : PanelContainer
{
	[Export] private LineEdit _titleLineEdit = null!;
	[Export] private TextEdit _descTextEdit = null!;

	[Export] private PackedScene _timeRowScene = null!;
	[Export] private VBoxContainer _timesContainer = null!;
	[Export] private Button _addTimeButton = null!;
	[Export] private TimeRow _durationRow = null;
	[Export] private OptionButton _patternOptionButton = null!;
	[Export] private Control _weeklyDayPickerContainer;
	[Export] private PackedScene _scopeDialogScene = null!;
	[Export] private TextureButton _deleteButton = null!;
	[Export] private TextureButton _saveButton = null!;

	private List<TimeRow> _timeRows = new();
	private TaskDefinition _definition;
	private DateTime _scheduledDateTime;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		_durationRow.SetDeleteButtonVisible(false);
		_patternOptionButton.Select(_patternOptionButton.GetItemIndex(4));
		TogglePatternConfigs(4);

		_patternOptionButton.ItemSelected += OnPatternSelected;
		_addTimeButton.Pressed += OnAddTimePressed;
		_deleteButton.Pressed += OnDeletePressed;
		_saveButton.Pressed += OnSavePressed;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
	public void Setup(TaskDefinition def)
	{
		ClearForm();
		_titleLineEdit.Text = def.Title;
		_descTextEdit.Text = def.Description;
		if (TaskManager.Instance.GetAllDefinitions()[def.Id].Rule != null)
		{
			foreach (TimeSpan time in TaskManager.Instance.GetAllDefinitions()[def.Id].Rule.Times)
			{
				AddTimeRow(time);
			}
			int pattern = (int)def.Rule.Pattern;
			_patternOptionButton.Select(_patternOptionButton.GetItemIndex(pattern));
			TogglePatternConfigs(pattern);
		}
		else
		{
			_patternOptionButton.Select(_patternOptionButton.GetItemIndex(4));
			TogglePatternConfigs(4);
		}
		_durationRow.Setup(def.Duration);
		_definition = def;
		GD.Print($"Successfully loaded task: {def.Title}");
	}
	private void OnAddTimePressed()
	{
		GD.Print("Adding row");
		AddTimeRow();
	}

	private void AddTimeRow(TimeSpan time = new())
	{
		var row = _timeRowScene.Instantiate<TimeRow>();
		_timesContainer.AddChild(row);
		
		row.Setup(time);
		row.DeleteRequested += OnRowDeleteRequested;
		_timeRows.Add(row);
	}

	private void OnRowDeleteRequested(TimeRow row)
	{
		_timeRows.Remove(row);
		row.QueueFree();
	}
	private void OnPatternSelected(long index)
	{
		GD.Print($"Selected {_patternOptionButton.GetSelectedId()}");
		TogglePatternConfigs(_patternOptionButton.GetSelectedId());
	}
	private void TogglePatternConfigs(int patternId)
	{
		if (_weeklyDayPickerContainer != null)
			_weeklyDayPickerContainer.Visible = (patternId == 2);
	}
	private void OnDeletePressed()
	{
		if (_definition != null)
		{
			if (_definition.Rule == null)
			{
				TaskManager.Instance.DeleteTask(_definition.Id);
			}
			else
			{
				var dialog = _scopeDialogScene.Instantiate<TaskScopeDialog>();
				GetTree().Root.AddChild(dialog);
				
				dialog.ScopeSelected += (scope) =>
				{
					switch (scope)
					{
						case TaskEditScope.This:
							TaskManager.Instance.CancelTaskInstance(_definition.Id, _scheduledDateTime);
							break;

						case TaskEditScope.ThisAndFuture:
							TaskManager.Instance.DiscontinueTask(_definition.Id, _scheduledDateTime);
							break;

						case TaskEditScope.All:
							TaskManager.Instance.DeleteTask(_definition.Id);
							break;
					}
				};
			}
		}
		ClearForm();
		CloseForm();
	}
	private void OnSavePressed()
	{
		string title = _titleLineEdit.Text.Trim();
		if (string.IsNullOrEmpty(title))
		{
			GD.PrintErr("Task title cannot be empty!");
			return;
		}

		string description = _descTextEdit.Text;
		TimeSpan duration = _durationRow?.GetTimeSpan() ?? new();
		
		RecurrencePattern pattern = (RecurrencePattern)_patternOptionButton.GetSelectedId();

		List<TimeSpan> times = new();
		foreach (var row in _timeRows)
		{
			times.Add(row.GetTimeSpan());
		}

		if (_definition == null)
		{
			TaskManager.Instance.CreateTask(
				title: title,
				description: description,
				icon: "default_icon",
				times: times,
				duration: duration,
				isScheduled: true,
				pattern: pattern,
				startDate: DateTime.Today,
				weekdays: [DateTime.Today.DayOfWeek]
			);
		}
		else
		{
			TaskManager.Instance.UpdateTask(
				taskId: _definition.Id,
				title: title,
				description: description,
				icon: "default_icon",
				times: times,
				duration: duration,
				pattern: pattern,
				startDate: DateTime.Today,
				weekdays: [DateTime.Today.DayOfWeek]
			);
		}
		
		GD.Print($"Successfully created task: {title}");
		ClearForm();
		CloseForm();
	}

	private void ClearForm()
	{
		_titleLineEdit.Clear();
		_descTextEdit.Text = string.Empty;
		_durationRow.Setup(new());
		_patternOptionButton.Select(0);
			
		foreach (var row in _timeRows)
		{
			row.QueueFree();
		}
		_timeRows.Clear();
		_definition = null;
	}
	private void CloseForm()
	{
		Visible = false;
	}
	public override void _ExitTree()
	{
		_saveButton.Pressed -= OnSavePressed;
	}
}
