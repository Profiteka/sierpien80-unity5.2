# Sierpień 80 – demo (Unity)

Demo VR na gogle Meta Quest 3. Dwie sceny: kabina żurawia o świcie 14 sierpnia 1980 r. i brama nr 2 wieczorem 27 sierpnia 1980 r.

## Jak otworzyć

1. Unity Hub, „Add”, „Add project from disk”, folder tego repozytorium. Wersja edytora: **6000.7.1f1** z dodatkiem Android Build Support (OpenJDK, Android SDK & NDK Tools).
2. Pierwsze otwarcie trwa kilka minut (import pakietów). Projekt sam ustawia OpenXR dla gogli Meta Quest.
3. Menu **Sierpień 80**:
   - „1. Ustaw projekt pod gogle” – sprawdza i uzupełnia ustawienia,
   - „2. Zbuduj plik APK” – wynik w `Build/Sierpien80.apk`,
   - „3. Zbuduj i uruchom na goglach” – gogle podłączone kablem USB, tryb dewelopera włączony.

Budowanie z wiersza poleceń:

```
Unity.exe -batchmode -quit -projectPath <folder> -buildTarget Android -executeMethod Sierpien80.EditorTools.ProjectSetup.BuildFromCommandLine -logFile build.log
```

## Budowa projektu

- Cała geometria, tekstury i część dźwięków powstają w kodzie przy starcie (`Assets/Scripts`). Scena `Assets/Scenes/Main.unity` jest pusta.
- Shadery: `Assets/Resources/Shaders`. Teksty i układ scen: `Assets/Resources/Content` (pliki JSON).
- Opis rozwiązań graficznych: `docs/GRAFIKA.md`.

## Licencje

- Czcionka Lato: SIL Open Font License 1.1 (`Assets/Resources/Fonts/LICENCJA-Lato-OFL.txt`).
- Pakiety Unity (URP, Input System, XR Management, OpenXR): Unity Companion License.
