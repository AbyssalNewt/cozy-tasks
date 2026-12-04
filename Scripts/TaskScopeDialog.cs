using Godot;
using System;

namespace Cozytasks.Scripts;

public enum TaskEditScope
{
	This,
	ThisAndFuture,
	All
}

public partial class TaskScopeDialog : Window
{
	[Export] private Button _btnThisOnly = null!;
	[Export] private Button _btnThisAndFuture = null!;
	[Export] private Button _btnAll = null!;

	public event Action<TaskEditScope>? ScopeSelected;

	public override void _Ready()
	{
		Hide();
		CloseRequested += OnCloseRequested;

		_btnThisOnly.Pressed += () => ChooseScope(TaskEditScope.This);
		_btnThisAndFuture.Pressed += () => ChooseScope(TaskEditScope.ThisAndFuture);
		_btnAll.Pressed += () => ChooseScope(TaskEditScope.All);
	}

	public void Open()
	{
		PopupCentered();
	}

	private void ChooseScope(TaskEditScope scope)
	{
		ScopeSelected?.Invoke(scope);
		Hide();
		QueueFree();
	}

	private void OnCloseRequested()
	{
		Hide();
		QueueFree();
	}
}
