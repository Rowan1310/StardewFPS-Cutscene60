
Public Class ModConfig

    Public Property AnimationMultiplier As Single = 1.0F

    Public Sub Normalize()

        If Single.IsNaN(AnimationMultiplier) OrElse
           Single.IsInfinity(AnimationMultiplier) Then

            AnimationMultiplier = 1.0F

        End If

        AnimationMultiplier = Math.Max(
            1.0F,
            Math.Min(3.0F, AnimationMultiplier)
        )

    End Sub

End Class
  
