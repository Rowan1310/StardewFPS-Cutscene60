
Imports System
Imports System.Reflection
Imports StardewModdingAPI
Imports StardewModdingAPI.Events
Imports StardewValley

Public Class Entry
    Inherits [Mod]

    Private _nativeTarget As TimeSpan
    Private _nativeFixedTimeStep As Boolean
    Private _nativeSettingsCaptured As Boolean = False

    Private _hasAppliedMode As Boolean = False
    Private _isNativeMode As Boolean = True

    Private _minigameManager As MinigameAnimationManager
    Private _config As ModConfig

    Private Const GameplayFps As Integer = 30

    Private Const GMCM_ID As String =
        "spacechase0.GenericModConfigMenu"

    Private Shared ReadOnly Fps30 As TimeSpan =
        TimeSpan.FromSeconds(1.0R / GameplayFps)

    Private Shared ReadOnly FestivalDataField As FieldInfo =
        GetType(StardewValley.Event).GetField(
            "festivalData",
            BindingFlags.Instance Or BindingFlags.NonPublic
        )

    Public Overrides Sub Entry(helper As IModHelper)

        _config = helper.ReadConfig(Of ModConfig)()
        _config.Normalize()

        _minigameManager = New MinigameAnimationManager()
        _minigameManager.Register(New CraneGameAnimationHandler(Me.Monitor))

        ' Register GMCM after all mods have initialized.
        AddHandler helper.Events.GameLoop.GameLaunched,
            AddressOf OnGameLaunched

        AddHandler helper.Events.GameLoop.UpdateTicked,
            AddressOf OnUpdateTicked

        Me.Monitor.Log(
            "StardewFPS-Cutscene60 initialized.",
            LogLevel.Info
        )

    End Sub

    ' ==========================================
    ' GAME LAUNCHED
    ' ==========================================

    Private Sub OnGameLaunched(
        sender As Object,
        e As GameLaunchedEventArgs)

        RegisterConfigMenu(Me.Helper)

    End Sub

    ' ==========================================
    ' GMCM CONFIGURATION
    ' ==========================================

    Private Sub RegisterConfigMenu(helper As IModHelper)

        Try

            Dim api =
                helper.ModRegistry.GetApi(Of IGenericModConfigMenuApi)(
                    GMCM_ID
                )

            If api Is Nothing Then

                Me.Monitor.Log(
                    "GMCM not installed. Using default configuration.",
                    LogLevel.Trace
                )

                Return

            End If

            api.Register(
                Me.ModManifest,
                AddressOf ResetConfig,
                AddressOf SaveConfig
            )

            api.AddNumberOption(
                Me.ModManifest,
                Function() _config.AnimationMultiplier,
                AddressOf SetAnimationMultiplier,
                Function() "Visual animation multiplier",
                Function() "Multiplier for supported visual animations.",
                1.0F,
                3.0F,
                0.1F,
                AddressOf FormatMultiplier
            )

            Me.Monitor.Log(
                "GMCM configuration registered.",
                LogLevel.Info
            )

        Catch ex As Exception

            Me.Monitor.Log(
                "Unable to register GMCM: " & ex.Message,
                LogLevel.Warn
            )

        End Try

    End Sub

    Private Sub SetAnimationMultiplier(value As Single)

        _config.AnimationMultiplier = value
        _config.Normalize()

    End Sub

    Private Function FormatMultiplier(value As Single) As String

        Return value.ToString("0.0") & "x"

    End Function

    Private Sub ResetConfig()

        _config = New ModConfig()
        _config.Normalize()

    End Sub

    Private Sub SaveConfig()

        _config.Normalize()
        Me.Helper.WriteConfig(_config)

    End Sub

    ' ==========================================
    ' UPDATE TICKED
    ' ==========================================

    Private Sub OnUpdateTicked(
        sender As Object,
        e As UpdateTickedEventArgs)

        Dim runner = GameRunner.instance

        If runner Is Nothing Then
            Return
        End If

        ' Capture native FPS settings.
        If Not _nativeSettingsCaptured Then

            _nativeTarget = runner.TargetElapsedTime
            _nativeFixedTimeStep = runner.IsFixedTimeStep

            _nativeSettingsCaptured = True

            Me.Monitor.Log(
                "Native FPS settings captured.",
                LogLevel.Trace
            )

        End If

        ' Minigame manager.
        If Game1.currentMinigame IsNot Nothing Then

            _minigameManager.Update(
                Game1.currentMinigame,
                _config.AnimationMultiplier
            )

        Else

            _minigameManager.Reset()

        End If

        Dim useNative As Boolean = ShouldUseNativeFPS()

        If useNative Then

            If Not _hasAppliedMode OrElse
                Not _isNativeMode Then

                ApplyNativeFPS(runner)

                _isNativeMode = True
                _hasAppliedMode = True

                Me.Monitor.Log(
                    "Native FPS mode activated.",
                    LogLevel.Trace
                )

            End If

        Else

            If Not _hasAppliedMode OrElse
                _isNativeMode OrElse
                runner.TargetElapsedTime <> Fps30 Then

                Apply30FPS(runner)

                _isNativeMode = False
                _hasAppliedMode = True

                Me.Monitor.Log(
                    "Gameplay FPS locked to 30.",
                    LogLevel.Trace
                )

            End If

        End If

    End Sub

    ' ==========================================
    ' FPS MODE DETECTION
    ' ==========================================

    Private Shared Function ShouldUseNativeFPS() As Boolean

        ' Title screen: Native FPS.
        If Not Context.IsWorldReady Then
            Return True
        End If

        ' Festival: Always 30 FPS.
        If IsFestivalActive() Then
            Return False
        End If

        ' Minigames: Keep the agreed 30 FPS cap.
        If Game1.currentMinigame IsNot Nothing Then
            Return False
        End If

        ' Cutscenes and ordinary events: Native FPS.
        If Game1.CurrentEvent IsNot Nothing OrElse
            Game1.eventUp Then

            Return True

        End If

        ' Normal gameplay: 30 FPS.
        Return False

    End Function

    ' ==========================================
    ' FESTIVAL DETECTION
    ' ==========================================

    Private Shared Function IsFestivalActive() As Boolean

        Dim currentEvent = Game1.CurrentEvent

        If currentEvent Is Nothing Then
            Return False
        End If

        If FestivalDataField Is Nothing Then
            Return False
        End If

        Try

            Dim festivalData As Object =
                FestivalDataField.GetValue(currentEvent)

            Return festivalData IsNot Nothing

        Catch
            Return False
        End Try

    End Function

    ' ==========================================
    ' FPS APPLICATION
    ' ==========================================

    Private Sub Apply30FPS(runner As GameRunner)

        runner.TargetElapsedTime = Fps30
        runner.IsFixedTimeStep = True

    End Sub

    Private Sub ApplyNativeFPS(runner As GameRunner)

        If Not _nativeSettingsCaptured Then
            Return
        End If

        runner.TargetElapsedTime = _nativeTarget
        runner.IsFixedTimeStep = _nativeFixedTimeStep

    End Sub

End Class
            
