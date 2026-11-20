
Imports System.Globalization
Imports StardewModdingAPI
Imports StardewModdingAPI.Events
Imports StardewValley

Public Class Entry
    Inherits [Mod]

    Private _gameplayTarget As TimeSpan? = Nothing
    Private _isForced60Fps As Boolean = False

    Private Shared ReadOnly Fps60 As TimeSpan =
        TimeSpan.FromSeconds(1.0R / 60.0R)

    Public Overrides Sub Entry(helper As IModHelper)
        helper.ConsoleCommands.Add(
            "fps",
            "Usage: fps <number>, gameplay FPS. Cutscenes and minigames stay at 60 FPS.",
            AddressOf SetFPS)

        AddHandler helper.Events.GameLoop.UpdateTicked,
            AddressOf OnUpdateTicked
    End Sub

    Public Sub SetFPS(command As String, args As String())
        If args Is Nothing OrElse args.Length = 0 Then
            Me.Monitor.Log(
                "Usage: fps <number> (example: fps 120).",
                LogLevel.Warn)
            Return
        End If

        Dim requestedFps As Double

        If Not Double.TryParse(
            args(0),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            requestedFps) _
            OrElse Double.IsNaN(requestedFps) _
            OrElse Double.IsInfinity(requestedFps) _
            OrElse requestedFps <= 0 Then

            Me.Monitor.Log(
                "FPS must be a number greater than 0.",
                LogLevel.Warn)
            Return
        End If

        Dim runner = GameRunner.instance

        If runner Is Nothing Then
            Me.Monitor.Log(
                "GameRunner is not ready yet; try again.",
                LogLevel.Warn)
            Return
        End If

        If Not _gameplayTarget.HasValue Then
            _gameplayTarget = runner.TargetElapsedTime
        End If

        _gameplayTarget =
            TimeSpan.FromSeconds(1.0R / requestedFps)

        If Is60FpsModeActive() Then
            ApplyTarget(runner, Fps60)
            _isForced60Fps = True
        Else
            ApplyTarget(runner, _gameplayTarget.Value)
            _isForced60Fps = False
        End If

        Me.Monitor.Log(
            $"Gameplay FPS set to {requestedFps.ToString(CultureInfo.InvariantCulture)}. Cutscenes and minigames are locked to 60 FPS, except fishing.",
            LogLevel.Info)
    End Sub

    Private Sub OnUpdateTicked(
        sender As Object,
        e As UpdateTickedEventArgs)

        Dim runner = GameRunner.instance

        If runner Is Nothing Then
            Return
        End If

        If Not _gameplayTarget.HasValue Then
            _gameplayTarget = runner.TargetElapsedTime
        End If

        Dim force60 As Boolean = Is60FpsModeActive()

        If force60 Then

            If Not _isForced60Fps OrElse
                runner.TargetElapsedTime <> Fps60 Then

                ApplyTarget(runner, Fps60)
            End If

            _isForced60Fps = True

        Else

            If _isForced60Fps Then
                ApplyTarget(runner, _gameplayTarget.Value)
            End If

            _isForced60Fps = False

        End If
    End Sub

    Private Shared Function Is60FpsModeActive() As Boolean

        Dim cutsceneActive As Boolean =
            Game1.CurrentEvent IsNot Nothing OrElse
            Game1.eventUp

        Dim minigameActive As Boolean =
            Game1.currentMinigame IsNot Nothing AndAlso
            Game1.currentMinigame.GetType().Name <> "FishingGame"

        Return cutsceneActive OrElse minigameActive

    End Function

    Private Shared Sub ApplyTarget(
        runner As GameRunner,
        target As TimeSpan)

        runner.TargetElapsedTime = target
        runner.IsFixedTimeStep = True

    End Sub

End Class
