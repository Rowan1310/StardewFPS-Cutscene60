
Public Interface IMinigameAnimationHandler

    ' Menentukan apakah handler cocok dengan minigame aktif.
    Function CanHandle(minigame As Object) As Boolean

    ' Mengatur multiplier animasi visual.
    Sub ApplyMultiplier(multiplier As Single)

    ' Mengembalikan kondisi handler ke keadaan awal.
    Sub Reset()

End Interface
