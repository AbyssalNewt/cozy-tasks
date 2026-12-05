#nullable enable
using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Cozytasks.Scripts;

public partial class CalendarViewController : Control
{
	[Export] private TextureButton _closeButton = null!;
	[Export] private TextureButton _prevButton = null!;
	[Export] private LineEdit _periodLabel = null!;
	[Export] private Button _todayButton = null!;
	[Export] private TextureButton _nextButton = null!;
	[Export] private OptionButton _viewModeOption = null!;

	[Export] private Control _dayViewRoot = null!;
	[Export] private Control _weekViewRoot = null!;
	[Export] private Control _monthViewRoot = null!;

	[Export] private Control _dayList = null!;
	[Export] private Container _weekColumnsContainer = null!;
	[Export] private GridContainer _monthGrid = null!;
	[Export] private PackedScene _taskRowScene = null!;
	[Export] private float _pixelsPerHour = 60f;
	// [Export] private TaskEdit _taskEditPanel = null!;

	[Signal]
	public delegate void EditTaskRequestedEventHandler(string definitionIdString);

	private ScheduleViewMode _mode = ScheduleViewMode.Day;
	private DateTime _anchorDate = DateTime.Today;

	private const float WeekScaleFactor = 0.65f;
	private const float HourLineThickness = 1f;

	public enum ScheduleViewMode
	{
		Day,
		Week,
		Month
	}

	public override void _Ready()
	{
		_closeButton.Pressed += () => Visible = false;
		_prevButton.Pressed += () => StepPeriod(-1);
		_nextButton.Pressed += () => StepPeriod(1);
		_todayButton.Pressed += () =>
		{
			_anchorDate = DateTime.Today;
			Refresh();
		};

		_viewModeOption.ItemSelected += OnViewModeSelected;

		if (TaskManager.Instance != null)
			TaskManager.Instance.TasksUpdated += Refresh;

		//_taskEditPanel.Visible = false;

		ConfigureFullRectViews();
		SetMode(_mode);
	}

	private void ConfigureFullRectViews()
	{
		Control[] roots =
		{
			_dayViewRoot,
			_weekViewRoot,
			_monthViewRoot
		};

		foreach (Control root in roots)
		{
			if (root == null)
				continue;

			root.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			root.SizeFlagsVertical = SizeFlags.ExpandFill;
		}

		if (_dayList != null)
		{
			_dayList.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			_dayList.SizeFlagsVertical = SizeFlags.ExpandFill;
			_dayList.ClipContents = true;
		}

		if (_weekColumnsContainer != null)
		{
			_weekColumnsContainer.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			_weekColumnsContainer.SizeFlagsVertical = SizeFlags.ExpandFill;
		}

		if (_monthGrid != null)
		{
			_monthGrid.Columns = 7;
			_monthGrid.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			_monthGrid.SizeFlagsVertical = SizeFlags.ExpandFill;
		}
	}

	public static (DateTime Start, DateTime End, string HeaderLabel) GetRange(
		DateTime anchorDate,
		ScheduleViewMode mode,
		DayOfWeek weekStart = DayOfWeek.Monday)
	{
		DateTime d = anchorDate.Date;

		return mode switch
		{
			ScheduleViewMode.Day => (
				d,
				d.AddDays(1).AddTicks(-1),
				d.ToString("ddd, MMM d, yyyy")
			),

			ScheduleViewMode.Week => GetWeekRange(d, weekStart),
			ScheduleViewMode.Month => GetMonthRange(d),

			_ => throw new ArgumentOutOfRangeException(
				nameof(mode), mode, null)
		};
	}

	public static DateTime StepAnchor(
		DateTime anchorDate,
		ScheduleViewMode mode,
		int direction)
	{
		return mode switch
		{
			ScheduleViewMode.Day => anchorDate.AddDays(direction),
			ScheduleViewMode.Week => anchorDate.AddDays(direction * 7),
			ScheduleViewMode.Month => anchorDate.AddMonths(direction),

			_ => throw new ArgumentOutOfRangeException(
				nameof(mode), mode, null)
		};
	}

	private static (DateTime, DateTime, string) GetWeekRange(
		DateTime d,
		DayOfWeek weekStart)
	{
		int diff = (7 + (d.DayOfWeek - weekStart)) % 7;

		DateTime start = d.AddDays(-diff);
		DateTime end = start.AddDays(7).AddTicks(-1);

		string label =
			$"{start:MMM d} – {start.AddDays(6):MMM d, yyyy}";

		return (start, end, label);
	}

	private static (DateTime, DateTime, string) GetMonthRange(DateTime d)
	{
		DateTime start = new DateTime(d.Year, d.Month, 1);
		DateTime end = start.AddMonths(1).AddTicks(-1);

		return (start, end, start.ToString("MMMM yyyy"));
	}

	private void SetMode(ScheduleViewMode newMode)
	{
		_mode = newMode;

		_dayViewRoot.Visible = _mode == ScheduleViewMode.Day;
		_weekViewRoot.Visible = _mode == ScheduleViewMode.Week;
		_monthViewRoot.Visible = _mode == ScheduleViewMode.Month;

		Refresh();
	}

	private void StepPeriod(int direction)
	{
		_anchorDate = StepAnchor(_anchorDate, _mode, direction);
		Refresh();
	}

	public void Refresh()
	{
		if (TaskManager.Instance == null)
			return;

		var (start, end, label) = GetRange(_anchorDate, _mode);

		_periodLabel.Text = label;

		List<TaskInstanceViewModel> items = TaskManager.Instance
			.GetMonthViewInstances(start, end)
			.OrderBy(vm => vm.ScheduledDateTime)
			.ToList();

		switch (_mode)
		{
			case ScheduleViewMode.Day:
				BuildDayView(items);
				break;

			case ScheduleViewMode.Week:
				BuildWeekView(start, items);
				break;

			case ScheduleViewMode.Month:
				BuildMonthView(start, items);
				break;
		}
	}

	private void OnViewModeSelected(long index)
	{
		int id = _viewModeOption.GetItemId((int)index);
		SetMode((ScheduleViewMode)id);
	}

	// ---------------------------------------------------------
	// Shared time geometry
	// ---------------------------------------------------------

	public static void ApplyTimeGeometry(
		Control item,
		TimeSpan startOfDay,
		TimeSpan duration,
		float pixelsPerHour,
		float leftMargin = 4f,
		float rightMargin = 4f,
		float minHeight = 20f,
		int laneIndex = 0,
		int laneCount = 1,
		float? parentWidthOverride = null)
	{
		float startHours = (float)startOfDay.TotalHours;
		float durationHours = Math.Max(
			0.25f,
			(float)duration.TotalHours);

		float top = startHours * pixelsPerHour;
		float height = Math.Max(
			minHeight,
			durationHours * pixelsPerHour);

		item.AnchorLeft = 0f;
		item.AnchorRight = 1f;
		item.AnchorTop = 0f;
		item.AnchorBottom = 0f;

		float parentWidth = parentWidthOverride ??
			(item.GetParent() is Control parentCtrl
			 && parentCtrl.Size.X > 0
				? parentCtrl.Size.X
				: 300f);

		float usableWidth = Math.Max(
			40f,
			parentWidth - leftMargin - rightMargin);

		float laneWidth = usableWidth / Math.Max(1, laneCount);

		float laneLeft = leftMargin + laneIndex * laneWidth;
		float laneRight = laneLeft + laneWidth;

		item.OffsetLeft = laneLeft;
		item.OffsetRight = -(parentWidth - laneRight);

		item.OffsetTop = top;
		item.OffsetBottom = top + height;

		item.CustomMinimumSize = new Vector2(0, height);
	}

	private static void AddHourGrid(
		Control parent,
		float pixelsPerHour,
		float labelWidth = 0f)
	{
		var lineColor = new Color(0.5f, 0.5f, 0.5f, 0.25f);

		for (int hour = 0; hour <= 24; hour++)
		{
			float y = hour * pixelsPerHour;

			var line = new ColorRect
			{
				Color = lineColor,
				MouseFilter = Control.MouseFilterEnum.Ignore,
				AnchorRight = 1f,
				OffsetLeft = labelWidth,
				OffsetTop = y,
				OffsetBottom = y + HourLineThickness
			};

			parent.AddChild(line);

			if (hour == 24 || labelWidth <= 0f)
				continue;

			var label = new Label
			{
				Text = $"{hour:00}:00",
				Position = new Vector2(0, y - 9f),
				MouseFilter = Control.MouseFilterEnum.Ignore
			};

			parent.AddChild(label);
		}
	}

	// ---------------------------------------------------------
	// Task overlap / lane calculation
	// ---------------------------------------------------------

	private static List<(TaskInstanceViewModel Item, int Lane, int TotalLanes)>
		ComputeLanes(IEnumerable<TaskInstanceViewModel> dayItems)
	{
		var sorted = dayItems
			.OrderBy(x => x.ScheduledDateTime)
			.ToList();

		var laneEnds = new List<DateTime>();

		var assignments =
			new List<(TaskInstanceViewModel Item, int Lane,
				DateTime Start, DateTime End)>();

		foreach (var vm in sorted)
		{
			DateTime start = vm.ScheduledDateTime;

			TimeSpan dur = vm.Duration > TimeSpan.Zero
				? vm.Duration
				: TimeSpan.FromMinutes(30);

			DateTime end = start + dur;

			int placedLane = -1;

			for (int l = 0; l < laneEnds.Count; l++)
			{
				if (laneEnds[l] <= start)
				{
					placedLane = l;
					laneEnds[l] = end;
					break;
				}
			}

			if (placedLane == -1)
			{
				placedLane = laneEnds.Count;
				laneEnds.Add(end);
			}

			assignments.Add((vm, placedLane, start, end));
		}

		var result =
			new List<(TaskInstanceViewModel, int, int)>(
				assignments.Count);

		foreach (var a in assignments)
		{
			int maxLane = assignments
				.Where(b => b.Start < a.End && b.End > a.Start)
				.Max(b => b.Lane);

			result.Add((a.Item, a.Lane, maxLane + 1));
		}

		return result;
	}

	// ---------------------------------------------------------
	// Day view
	// ---------------------------------------------------------

	private void BuildDayView(List<TaskInstanceViewModel> items)
	{
		ClearChildren(_dayList);

		float totalHeight = 24f * _pixelsPerHour;

		float viewportWidth = _dayViewRoot.Size.X > 0
			? _dayViewRoot.Size.X - 16f
			: 0f;

		_dayList.CustomMinimumSize = new Vector2(
			viewportWidth,
			totalHeight);

		AddHourGrid(
			_dayList,
			_pixelsPerHour,
			labelWidth: 56f);

		foreach (var (vm, lane, totalLanes) in ComputeLanes(items))
		{
			Control row = CreateTaskRow(vm);
			_dayList.AddChild(row);

			TimeSpan duration = vm.Duration > TimeSpan.Zero
				? vm.Duration
				: TimeSpan.FromMinutes(30);

			ApplyTimeGeometry(
				row,
				vm.ScheduledDateTime.TimeOfDay,
				duration,
				_pixelsPerHour,
				leftMargin: 56f,
				rightMargin: 8f,
				laneIndex: lane,
				laneCount: totalLanes);
		}
	}

	// ---------------------------------------------------------
	// Week view
	// ---------------------------------------------------------

	private void BuildWeekView(
		DateTime weekStart,
		List<TaskInstanceViewModel> items)
	{
		ClearChildren(_weekColumnsContainer);

		var byDay = items.ToLookup(
			vm => vm.ScheduledDateTime.Date);

		float weekScale = _pixelsPerHour * WeekScaleFactor;
		float totalHeight = 24f * weekScale;

		for (int i = 0; i < 7; i++)
		{
			DateTime day = weekStart.AddDays(i).Date;

			var col = new VBoxContainer
			{
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				SizeFlagsVertical = SizeFlags.ExpandFill,
				CustomMinimumSize = new Vector2(110f, 0f)
			};

			_weekColumnsContainer.AddChild(col);

			col.AddChild(new Label
			{
				Text = day.ToString("ddd d")
			});

			var track = new Control
			{
				CustomMinimumSize = new Vector2(0f, totalHeight),
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				SizeFlagsVertical = SizeFlags.ExpandFill,
				ClipContents = true
			};

			col.AddChild(track);

			// Horizontal hour markings.
			if (i==0) AddHourGrid(track, weekScale, labelWidth: 42f);
			else AddHourGrid(track, weekScale);

			// Vertical separator at the right edge of each day.
			if (i < 6)
			{
				var separator = new ColorRect
				{
					Color = new Color(0.5f, 0.5f, 0.5f, 0.4f),
					MouseFilter = Control.MouseFilterEnum.Ignore,

					AnchorLeft = 1f,
					AnchorRight = 1f,
					AnchorBottom = 1f,

					OffsetLeft = -1f,
					OffsetRight = 0f
				};

				track.AddChild(separator);
			}

			float colWidth = col.Size.X > 0f
				? col.Size.X
				: col.CustomMinimumSize.X;

			foreach (var (vm, lane, totalLanes)
					 in ComputeLanes(byDay[day]))
			{
				TimeSpan duration = vm.Duration > TimeSpan.Zero
					? vm.Duration
					: TimeSpan.FromMinutes(30);

				int lanes = Math.Max(1, totalLanes);

				float laneWidth =
					Math.Max(16f, colWidth - 4f) / lanes;

				float height = Math.Max(
					18f,
					(float)Math.Max(0.25, duration.TotalHours)
					* weekScale);

				string timeText =
					vm.ScheduledDateTime.ToString("hh:mm tt");

				bool showTime = height >= 28f;

				bool showDesc =
					!string.IsNullOrWhiteSpace(vm.Description)
					&& height >= 44f;

				var lines = new List<string> { vm.Title };

				if (showTime)
					lines.Add(timeText);

				if (showDesc)
					lines.Add(vm.Description!);

				var btn = new Button
				{
					Text = string.Join("\n", lines),
					Alignment = HorizontalAlignment.Left,
					AutowrapMode = TextServer.AutowrapMode.WordSmart,
					ClipText = true
				};

				btn.AddThemeFontSizeOverride("font_size", 11);
				btn.AddThemeConstantOverride("h_separation", 2);
				btn.AddThemeConstantOverride("line_spacing", 1);

				float neededH = lines.Count * 14f + 8f;

				float wFade = Math.Clamp(
					(laneWidth - 24f) / 36f,
					0.2f,
					1f);

				float hFade = neededH > height
					? Math.Clamp(height / neededH, 0.25f, 1f)
					: 1f;

				float alpha = Math.Clamp(
					Math.Min(wFade, hFade),
					0.2f,
					1f);

				btn.Modulate = new Color(
					1f, 1f, 1f, alpha);

				string defId = vm.DefinitionId.ToString();

				btn.Pressed += () =>
					EmitSignal(SignalName.EditTaskRequested, defId);

				track.AddChild(btn);

				ApplyTimeGeometry(
					btn,
					vm.ScheduledDateTime.TimeOfDay,
					duration,
					weekScale,
					leftMargin: i==0? 44f:2f,
					rightMargin: 2f,
					minHeight: 18f,
					laneIndex: lane,
					laneCount: lanes,
					parentWidthOverride: colWidth);
			}
		}
	}

	// ---------------------------------------------------------
	// Month view
	// ---------------------------------------------------------

	private void BuildMonthView(
		DateTime monthStart,
		List<TaskInstanceViewModel> items)
	{
		ClearChildren(_monthGrid);

		_monthGrid.Columns = 7;

		int hSep = _monthGrid.GetThemeConstant("h_separation");
		int vSep = _monthGrid.GetThemeConstant("v_separation");

		_monthGrid.AddThemeConstantOverride("h_separation", hSep);
		_monthGrid.AddThemeConstantOverride("v_separation", vSep);

		int leadingBlanks =
			(7 + (monthStart.DayOfWeek - DayOfWeek.Monday)) % 7;

		int daysInMonth =
			DateTime.DaysInMonth(monthStart.Year, monthStart.Month);

		int rowCount = Math.Max(
			1,
			(int)Math.Ceiling((leadingBlanks + daysInMonth) / 7.0));

		float screenHeight = GetViewportRect().Size.Y;

		float topBarHeight =
			_viewModeOption.GetParent() is Control topBar
				? topBar.Size.Y
				: 0f;

		float availableHeight = Math.Max(
			120f,
			screenHeight - topBarHeight - (rowCount - 1) * vSep);

		float cellHeight = Math.Max(
			40f,
			availableHeight / rowCount);

		// Measure real heights from sample/theme controls.
		var sampleCell = new PanelContainer();
		var sampleVBox = new VBoxContainer();

		sampleCell.AddChild(sampleVBox);

		float cellPadY = Math.Max(
			0f,
			sampleCell.GetCombinedMinimumSize().Y
			- sampleVBox.GetCombinedMinimumSize().Y);

		float chipGap = Math.Max(
			0f,
			sampleVBox.GetThemeConstant("separation"));

		var headerProbe = new Label
		{
			Text = "31 (99) (+99 more)"
		};

		sampleVBox.AddChild(headerProbe);

		float headerHeight =
			headerProbe.GetCombinedMinimumSize().Y;

		var chipProbe = new Button
		{
			Text = "00:00 Sample",
			ClipText = true,
			Alignment = HorizontalAlignment.Left,
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};

		sampleVBox.AddChild(chipProbe);

		float chipHeight =
			chipProbe.GetCombinedMinimumSize().Y;

		sampleCell.QueueFree();

		for (int i = 0; i < leadingBlanks; i++)
		{
			_monthGrid.AddChild(new Control
			{
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				CustomMinimumSize = new Vector2(0f, cellHeight)
			});
		}

		var byDay = items.ToLookup(
			vm => vm.ScheduledDateTime.Date);

		for (int dayNum = 1; dayNum <= daysInMonth; dayNum++)
		{
			DateTime day = new DateTime(
				monthStart.Year,
				monthStart.Month,
				dayNum);

			var dayItems = byDay[day].ToList();
			int taskCount = dayItems.Count;

			var cell = new PanelContainer
			{
				SizeFlagsHorizontal = SizeFlags.ExpandFill,
				CustomMinimumSize = new Vector2(0f, cellHeight),
				ClipContents = true
			};

			var vbox = new VBoxContainer
			{
				SizeFlagsHorizontal = SizeFlags.ExpandFill
			};

			vbox.AddThemeConstantOverride(
				"separation",
				(int)chipGap);

			var headerLabel = new Label
			{
				Text = $"{dayNum} ({taskCount})"
			};

			vbox.AddChild(headerLabel);

			float usableHeight = Math.Max(
				0f,
				cellHeight - cellPadY - headerHeight - chipGap);

			int maxChips = Math.Max(
				0,
				(int)Math.Floor(
					(usableHeight + chipGap)
					/ (chipHeight + chipGap)));

			int rendered = Math.Min(
				dayItems.Count,
				maxChips);

			for (int idx = 0; idx < rendered; idx++)
			{
				var vm = dayItems[idx];

				var chip = new Button
				{
					Text = $"{vm.ScheduledDateTime:HH:mm} {vm.Title}",
					ClipText = true,
					Alignment = HorizontalAlignment.Left,
					SizeFlagsHorizontal = SizeFlags.ExpandFill
				};

				string defId = vm.DefinitionId.ToString();
				chip.Pressed += () => EmitSignal(SignalName.EditTaskRequested, defId);

				vbox.AddChild(chip);
			}

			int hiddenCount = taskCount - rendered;

			if (hiddenCount > 0)
			{
				headerLabel.Text =
					$"{dayNum} ({taskCount}) (+{hiddenCount} more)";
			}

			cell.AddChild(vbox);
			_monthGrid.AddChild(cell);
		}
	}

	// ---------------------------------------------------------
	// Utilities
	// ---------------------------------------------------------

	private Control CreateTaskRow(TaskInstanceViewModel vm)
	{
		TaskRow row = _taskRowScene.Instantiate<TaskRow>();

		row.SizeFlagsHorizontal = SizeFlags.ExpandFill;

		// row.EditRequested += id =>
		// 	EmitSignal(SignalName.EditTaskRequested, id);

		row.Setup(vm);

		return row;
	}

	private static void ClearChildren(Node parent)
	{
		foreach (Node child in parent.GetChildren())
			child.QueueFree();
	}

	public override void _ExitTree()
	{
		_viewModeOption.ItemSelected -= OnViewModeSelected;

		if (TaskManager.Instance != null)
			TaskManager.Instance.TasksUpdated -= Refresh;
	}
}
