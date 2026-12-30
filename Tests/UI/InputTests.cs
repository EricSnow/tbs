using System;
using System.Collections.Generic;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using TBS.UI.Input;
using TBS.UI.ScreenManagement;

namespace TBS.Tests.UI
{
	[TestClass]
	public class InputStateTests
	{
		private IInputDevices _devices;
		private KeyboardState _keyboard;
		private readonly GamePadState[] _gamePads = new GamePadState[4];
		private InputState _input;

		[TestInitialize]
		public void SetUp()
		{
			_devices = A.Fake<IInputDevices>();
			A.CallTo(() => _devices.GetKeyboardState()).ReturnsLazily(() => _keyboard);
			A.CallTo(() => _devices.GetGamePadState(A<PlayerIndex>._))
				.ReturnsLazily((PlayerIndex index) => _gamePads[(int)index]);
			A.CallTo(() => _devices.ReadGestures()).Returns(new List<GestureSample>());
			_input = new InputState(_devices);
		}

		private void Press(params Keys[] keys)
		{
			_keyboard = new KeyboardState(keys);
			_input.Update();
		}

		private void PressButtons(PlayerIndex player, params Buttons[] buttons)
		{
			_gamePads[(int)player] = new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, buttons);
			_input.Update();
		}

		[TestMethod]
		public void Update_ReadsEveryDevice()
		{
			_input.Update();

			A.CallTo(() => _devices.GetKeyboardState()).MustHaveHappened(InputState.MaxInputs, Times.Exactly);
			A.CallTo(() => _devices.GetGamePadState(PlayerIndex.Four)).MustHaveHappenedOnceExactly();
			A.CallTo(() => _devices.GetTouchState()).MustHaveHappenedOnceExactly();
			A.CallTo(() => _devices.ReadGestures()).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void Update_CollectsGestures()
		{
			var tap = new GestureSample(GestureType.Tap, System.TimeSpan.Zero, Vector2.One, Vector2.Zero, Vector2.Zero, Vector2.Zero);
			A.CallTo(() => _devices.ReadGestures()).Returns(new List<GestureSample> { tap });

			_input.Update();
			_input.Update();

			Assert.AreEqual(1, _input.Gestures.Count, "cleared each update");
			Assert.AreEqual(GestureType.Tap, _input.Gestures[0].GestureType);
		}

		[TestMethod]
		public void IsNewKeyPress_OnlyOnTheFirstFrame()
		{
			PlayerIndex index;

			Press(Keys.A);
			Assert.IsTrue(_input.IsNewKeyPress(Keys.A, PlayerIndex.One, out index));
			Assert.AreEqual(PlayerIndex.One, index);
			Assert.IsTrue(_input.IsNewKeyPress(Keys.A, null, out index), "any player");

			Press(Keys.A);
			Assert.IsFalse(_input.IsNewKeyPress(Keys.A, null, out index), "held");

			Press();
			Assert.IsFalse(_input.IsNewKeyPress(Keys.A, null, out index), "released");
		}

		[TestMethod]
		public void IsNewButtonPress_ForAGivenOrAnyPlayer()
		{
			PlayerIndex index;

			PressButtons(PlayerIndex.Three, Buttons.X);

			Assert.IsTrue(_input.IsNewButtonPress(Buttons.X, null, out index));
			Assert.AreEqual(PlayerIndex.Three, index);
			Assert.IsTrue(_input.IsNewButtonPress(Buttons.X, PlayerIndex.Three, out index));
			Assert.IsFalse(_input.IsNewButtonPress(Buttons.X, PlayerIndex.One, out index));
			Assert.IsTrue(_input.GamePadWasConnected[2]);
			Assert.IsFalse(_input.GamePadWasConnected[0]);
		}

		[TestMethod]
		[DataRow(Keys.Space)]
		[DataRow(Keys.Enter)]
		public void IsMenuSelect_Keys(Keys key)
		{
			Press(key);
			Assert.IsTrue(_input.IsMenuSelect(null, out _));
		}

		[TestMethod]
		[DataRow(Buttons.A)]
		[DataRow(Buttons.Start)]
		public void IsMenuSelect_Buttons(Buttons button)
		{
			PressButtons(PlayerIndex.One, button);
			Assert.IsTrue(_input.IsMenuSelect(PlayerIndex.One, out _));
		}

		[TestMethod]
		public void IsMenuCancel()
		{
			Press(Keys.Escape);
			Assert.IsTrue(_input.IsMenuCancel(null, out _));
			Press();
			PressButtons(PlayerIndex.One, Buttons.B);
			Assert.IsTrue(_input.IsMenuCancel(null, out _));
			PressButtons(PlayerIndex.One);
			PressButtons(PlayerIndex.One, Buttons.Back);
			Assert.IsTrue(_input.IsMenuCancel(null, out _));
		}

		[TestMethod]
		public void IsMenuUpAndDown()
		{
			Press(Keys.Up);
			Assert.IsTrue(_input.IsMenuUp(null));
			Assert.IsFalse(_input.IsMenuDown(null));
			Press();
			Press(Keys.Down);
			Assert.IsTrue(_input.IsMenuDown(null));
			Press();
			PressButtons(PlayerIndex.One, Buttons.DPadUp);
			Assert.IsTrue(_input.IsMenuUp(PlayerIndex.One));
			PressButtons(PlayerIndex.One, Buttons.LeftThumbstickDown);
			Assert.IsTrue(_input.IsMenuDown(PlayerIndex.One));
		}

		[TestMethod]
		public void IsMenuLeftAndRight()
		{
			Press(Keys.Left);
			Assert.IsTrue(_input.IsMenuLeft(null));
			Assert.IsFalse(_input.IsMenuRight(null));
			Press();
			Press(Keys.Right);
			Assert.IsTrue(_input.IsMenuRight(null));
			Press();
			PressButtons(PlayerIndex.One, Buttons.DPadLeft);
			Assert.IsTrue(_input.IsMenuLeft(PlayerIndex.One));
			PressButtons(PlayerIndex.One, Buttons.LeftThumbstickRight);
			Assert.IsTrue(_input.IsMenuRight(PlayerIndex.One));
		}

		[TestMethod]
		public void IsPauseGame()
		{
			Assert.IsFalse(_input.IsPauseGame(null));
			Press(Keys.Escape);
			Assert.IsTrue(_input.IsPauseGame(null));
			Press();
			PressButtons(PlayerIndex.Two, Buttons.Start);
			Assert.IsTrue(_input.IsPauseGame(null));
		}
	}

	[TestClass]
	public class MouseTrackerTests
	{
		private IGameActivity _activity;
		private MouseTracker _mouse;

		[TestInitialize]
		public void SetUp()
		{
			_activity = A.Fake<IGameActivity>();
			A.CallTo(() => _activity.IsActive).Returns(true);
			_mouse = new MouseTracker(_activity);
		}

		private static MouseState State(int x, int y, ButtonState left = ButtonState.Released, ButtonState middle = ButtonState.Released,
			ButtonState right = ButtonState.Released, ButtonState x1 = ButtonState.Released, ButtonState x2 = ButtonState.Released) =>
			new MouseState(x, y, 0, left, middle, right, x1, x2);

		[TestMethod]
		public void Position_FollowsTheMouseWhileActive()
		{
			_mouse.Update(State(12, 34));

			Assert.AreEqual(12, _mouse.X);
			Assert.AreEqual(34, _mouse.Y);
			Assert.AreEqual(new Point(12, 34), _mouse.Position);
			Assert.IsFalse(string.IsNullOrEmpty(_mouse.ToString()));

			A.CallTo(() => _activity.IsActive).Returns(false);
			Assert.AreEqual(new Point(-1, -1), _mouse.Position);
		}

		[TestMethod]
		[DataRow(nameof(MouseButton.Left))]
		[DataRow(nameof(MouseButton.Middle))]
		[DataRow(nameof(MouseButton.Right))]
		[DataRow(nameof(MouseButton.X1))]
		[DataRow(nameof(MouseButton.X2))]
		// The name, not the enum: a public test method can't take the internal MouseButton.
		public void Buttons_PressClickHoldRelease(string buttonName)
		{
			var button = Enum.Parse<MouseButton>(buttonName);
			MouseState Down() => State(0, 0,
				button == MouseButton.Left ? ButtonState.Pressed : ButtonState.Released,
				button == MouseButton.Middle ? ButtonState.Pressed : ButtonState.Released,
				button == MouseButton.Right ? ButtonState.Pressed : ButtonState.Released,
				button == MouseButton.X1 ? ButtonState.Pressed : ButtonState.Released,
				button == MouseButton.X2 ? ButtonState.Pressed : ButtonState.Released);

			_mouse.Update(State(0, 0));
			Assert.IsFalse(_mouse.Pressed(button));
			Assert.IsTrue(_mouse.Hold(button, ButtonState.Released));

			_mouse.Update(Down());
			Assert.IsTrue(_mouse.Pressed(button));
			Assert.IsTrue(_mouse.Clicked(button));
			Assert.IsFalse(_mouse.Hold(button));

			_mouse.Update(Down());
			Assert.IsFalse(_mouse.Clicked(button), "only on the first frame");
			Assert.IsTrue(_mouse.Hold(button));

			_mouse.Update(State(0, 0));
			Assert.IsTrue(_mouse.Released(button));
			Assert.IsFalse(_mouse.Pressed(button));
		}

		[TestMethod]
		public void Buttons_IgnoredWhileInactive()
		{
			_mouse.Update(State(0, 0));
			_mouse.Update(State(0, 0, ButtonState.Pressed));
			A.CallTo(() => _activity.IsActive).Returns(false);

			Assert.IsFalse(_mouse.Pressed(MouseButton.Left));
			Assert.IsFalse(_mouse.Clicked(MouseButton.Left));
			Assert.IsFalse(_mouse.Released(MouseButton.Left));
			Assert.IsFalse(_mouse.Hold(MouseButton.Left));
		}

		[TestMethod]
		public void UnknownButton_IsNeverPressed()
		{
			_mouse.Update(State(0, 0, ButtonState.Pressed));
			var unknown = (MouseButton)99;

			Assert.IsFalse(_mouse.Pressed(unknown));
			Assert.IsFalse(_mouse.Clicked(unknown));
			Assert.IsFalse(_mouse.Released(unknown));
			Assert.IsFalse(_mouse.Hold(unknown));
		}

		[TestMethod]
		public void Selection_IsTheDraggedRectangle()
		{
			_mouse.Update(State(10, 20));
			_mouse.Update(State(10, 20, ButtonState.Pressed));
			Assert.AreEqual(new Rectangle(10, 20, 0, 0), _mouse.Selection);

			_mouse.Update(State(50, 60, ButtonState.Pressed));
			Assert.AreEqual(new Rectangle(10, 20, 40, 40), _mouse.Selection);

			_mouse.Update(State(50, 60));
			Assert.AreEqual(Rectangle.Empty, _mouse.Selection);
		}
	}

	[TestClass]
	public class KeyboardTrackerTests
	{
		private IGameActivity _activity;
		private KeyboardTracker _keyboard;

		[TestInitialize]
		public void SetUp()
		{
			_activity = A.Fake<IGameActivity>();
			A.CallTo(() => _activity.IsActive).Returns(true);
			_keyboard = new KeyboardTracker(_activity);
		}

		[TestMethod]
		public void KeyStates()
		{
			_keyboard.Update(new KeyboardState());
			Assert.IsTrue(_keyboard.NoPress());
			Assert.IsFalse(_keyboard.Press());

			_keyboard.Update(new KeyboardState(Keys.A));
			Assert.IsTrue(_keyboard.Pressed(Keys.A));
			Assert.IsTrue(_keyboard.Released(Keys.B));
			Assert.IsTrue(_keyboard.NewPress(Keys.A));
			Assert.IsTrue(_keyboard.NewPress());
			Assert.IsTrue(_keyboard.Press());
			Assert.IsFalse(_keyboard.NoPress());

			_keyboard.Update(new KeyboardState(Keys.A));
			Assert.IsFalse(_keyboard.NewPress(Keys.A), "held");
			Assert.IsFalse(_keyboard.NewPress());

			_keyboard.Update(new KeyboardState());
			Assert.IsTrue(_keyboard.NewRelease(Keys.A));
			Assert.IsTrue(_keyboard.NewRelease());
			Assert.IsFalse(string.IsNullOrEmpty(_keyboard.ToString()));
		}

		[TestMethod]
		public void KeyStates_IgnoredWhileInactive()
		{
			_keyboard.Update(new KeyboardState());
			_keyboard.Update(new KeyboardState(Keys.A));
			A.CallTo(() => _activity.IsActive).Returns(false);

			Assert.IsFalse(_keyboard.Pressed(Keys.A));
			Assert.IsFalse(_keyboard.Released(Keys.B));
			Assert.IsFalse(_keyboard.NewPress(Keys.A));
			Assert.IsFalse(_keyboard.NewPress());
			Assert.IsFalse(_keyboard.NewRelease(Keys.A));
			Assert.IsFalse(_keyboard.NewRelease());
			Assert.IsFalse(_keyboard.Press());
			Assert.IsFalse(_keyboard.NoPress());
		}

		[TestMethod]
		public void TextInput_TypesAndDeletesCharacters()
		{
			var entered = 0;
			_keyboard.GetText = true;
			_keyboard.TextEntered += (sender, e) => entered++;

			_keyboard.OnTextInput(null, new TextInputEventArgs('H'));
			_keyboard.OnTextInput(null, new TextInputEventArgs('é'));
			_keyboard.OnTextInput(null, new TextInputEventArgs('x'));
			_keyboard.OnTextInput(null, new TextInputEventArgs('\b', Keys.Back));

			Assert.AreEqual("Hé", _keyboard.Text);
			Assert.AreEqual(4, entered);
		}

		[TestMethod]
		public void TextInput_IgnoresControlCharactersAndBackspaceOnEmptyText()
		{
			var entered = 0;
			_keyboard.GetText = true;
			_keyboard.TextEntered += (sender, e) => entered++;

			_keyboard.OnTextInput(null, new TextInputEventArgs('\b'));
			_keyboard.OnTextInput(null, new TextInputEventArgs('\r', Keys.Enter));

			Assert.AreEqual("", _keyboard.Text);
			Assert.AreEqual(0, entered);
		}

		[TestMethod]
		public void TextInput_IgnoredUnlessGettingText()
		{
			_keyboard.GetText = false;

			_keyboard.OnTextInput(null, new TextInputEventArgs('a'));

			Assert.AreEqual("", _keyboard.Text);
		}

		[TestMethod]
		public void GetText_ResetsTheTextAndHandlers()
		{
			var entered = 0;
			_keyboard.GetText = true;
			_keyboard.TextEntered += (sender, e) => entered++;
			_keyboard.OnTextInput(null, new TextInputEventArgs('a'));

			_keyboard.GetText = true;
			_keyboard.OnTextInput(null, new TextInputEventArgs('b'));

			Assert.IsTrue(_keyboard.GetText);
			Assert.AreEqual("b", _keyboard.Text);
			Assert.AreEqual(1, entered, "the handler was removed");
		}

		[TestMethod]
		public void Modifiers_LeftAndRightCountTheSame()
		{
			_keyboard.Update(new KeyboardState(Keys.A));
			Assert.AreEqual(KeyModifiers.None, _keyboard.Modifiers());

			_keyboard.Update(new KeyboardState(Keys.LeftControl, Keys.RightAlt, Keys.RightShift));
			Assert.AreEqual(KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift, _keyboard.Modifiers());

			_keyboard.Update(new KeyboardState(Keys.RightControl, Keys.LeftAlt, Keys.LeftShift));
			Assert.AreEqual(KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift, _keyboard.Modifiers());
		}

		[TestMethod]
		public void Bindings_NeedExactlyTheirModifiers()
		{
			var tab = new KeyBinding(Keys.Tab);
			var shiftTab = new KeyBinding(Keys.Tab, KeyModifiers.Shift);
			_keyboard.Update(new KeyboardState());

			_keyboard.Update(new KeyboardState(Keys.LeftShift, Keys.Tab));
			Assert.IsTrue(_keyboard.NewPress(shiftTab));
			Assert.IsTrue(_keyboard.Pressed(shiftTab));
			Assert.IsFalse(_keyboard.NewPress(tab), "Shift is held");
			Assert.IsFalse(_keyboard.Pressed(tab));

			_keyboard.Update(new KeyboardState(Keys.LeftShift, Keys.Tab));
			Assert.IsFalse(_keyboard.NewPress(shiftTab), "held");
			Assert.IsTrue(_keyboard.Pressed(shiftTab));

			_keyboard.Update(new KeyboardState(Keys.Tab));
			Assert.IsTrue(_keyboard.Pressed(tab));
			Assert.IsFalse(_keyboard.Pressed(shiftTab), "Shift was let go");

			_keyboard.Update(new KeyboardState(Keys.LeftControl, Keys.LeftShift, Keys.Tab));
			Assert.IsFalse(_keyboard.Pressed(shiftTab), "Ctrl is held too");
		}

		[TestMethod]
		public void TryGetNewKey_GivesTheKeyJustPressed_WithItsModifiers()
		{
			_keyboard.Update(new KeyboardState());
			Assert.IsFalse(_keyboard.TryGetNewKey(out _));

			_keyboard.Update(new KeyboardState(Keys.LeftControl));
			Assert.IsFalse(_keyboard.TryGetNewKey(out _), "a modifier alone isn't a key");

			_keyboard.Update(new KeyboardState(Keys.LeftControl, Keys.N));
			Assert.IsTrue(_keyboard.TryGetNewKey(out var binding));
			Assert.AreEqual(new KeyBinding(Keys.N, KeyModifiers.Control), binding);

			_keyboard.Update(new KeyboardState(Keys.LeftControl, Keys.N));
			Assert.IsFalse(_keyboard.TryGetNewKey(out _), "held, not new");
		}

		[TestMethod]
		public void TryGetNewKey_WhileTheGameIsInTheBackground_GivesNothing()
		{
			_keyboard.Update(new KeyboardState());
			_keyboard.Update(new KeyboardState(Keys.N));
			A.CallTo(() => _activity.IsActive).Returns(false);

			Assert.IsFalse(_keyboard.TryGetNewKey(out _));
			Assert.IsFalse(_keyboard.Pressed(new KeyBinding(Keys.N)));
		}
	}
}
