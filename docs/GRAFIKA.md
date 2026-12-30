# Grafika i zmiany w wersji Unity

Dokument opisuje, jak w projekcie zrealizowano listę zmian z 30 grudnia 2026 r. i gdzie w kodzie znajduje się każde rozwiązanie. Obraz nie ma być wierną kopią rzeczywistości. Ma być przyjemny dla oka i oddawać klimat stoczni z 1980 r.: farba jest spłowiała, stal ma rdzawe zacieki, beton i bruk są brudne, szyby zakurzone.

## Zmiany w działaniu

| Zmiana | Jak działa | Gdzie w kodzie |
|---|---|---|
| Przycisk „Dalej” zawsze po prawej | Plansza końcowa ma „Jeszcze raz” po lewej, a „Dalej” albo „Zakończ” po prawej. Przyciski w rzędzie są układane od lewej w kolejności podanej w kodzie. | `Assets/Scripts/Core/App.cs` (`SceneKit.EndBoard`), `Assets/Scripts/Core/Ui.cs` (`Panel.Buttons`) |
| Stała wysokość startu | Po naciśnięciu spustu na planszy „Zanim zaczniesz” scena ustawia gracza tak, żeby jego oczy były w ustalonym punkcie: w kabinie żurawia 1,2 m nad podłogą kabiny (pozycja siedząca), przy bramie 1,65 m nad placem (pozycja stojąca). Nie ma znaczenia, czy gracz naprawdę stoi, czy siedzi. Dalsze ruchy głowy działają normalnie. | `Assets/Scripts/Core/Rig.cs` (`Rig.Place`), `Scene1.cs`, `Scene2.cs` |
| Dłonie zamiast kontrolerów | Kontrolerów nie widać. W ich miejscu są modele dłoni z rękawami. Dłoń zaciska się na gałce dźwigni, wskazuje palcem przy wybieraniu przycisków i rozmówców, a lewa dłoń trzyma paczkę. | `Assets/Scripts/Core/Hands.cs`, `Scene1.cs` (dźwignie), `Scene2.cs` (paczka) |

## Zmiany w wyglądzie

- **Mniej „blokowatości”.** Bryły mają zaokrąglone krawędzie, rury i słupy mają przekrój wielokątny o wielu ścianach, kadłuby statków i sekcje powstają z przekrojów łączonych płynnie. Budowniczy siatek: `Assets/Scripts/Core/Mb.cs`.
- **Widok z żurawia.** Morze z falami i odbiciem słońca, niebo z chmurami, nabrzeże, pirsy, trzy statki, drugi brzeg z zabudową i żurawiami, dalsze hale, komin, wieża ciśnień i zabudowa miasta: `Assets/Scripts/Scenes/Scene1World.cs`.
- **Widok spod bramy.** Brama z prętów, mur z cegły, biuro przepustek ze świecącym oknem, słup z głośnikami, kwiaty, lampy z poświatą, hale i żurawie stoczni za bramą, bloki z oświetlonymi oknami za plecami: `Assets/Scripts/Scenes/Scene2World.cs`.
- **Tekstury.** Szesnaście materiałów (farba, beton, cegła, blacha falista, asfalt, drewno, tkanina, skóra, tynk, poszycie kadłuba, bruk, papier, gładka powierzchnia, dach, grunt, stal) powstaje w kodzie przy starcie: `Assets/Scripts/Core/Tex.cs`. W teksturach nie ma napisów, znaków ani wizerunków.

## Techniki graficzne

| Technika | Gdzie jest użyta | Pliki |
|---|---|---|
| Procedural Noise (szum proceduralny) | Wszystkie tekstury materiałów, chmury, fale, zabrudzenia i zacieki liczone w przestrzeni świata, brud na szybie kabiny. | `Tex.cs`, `S80Common.hlsl`, `S80Sky.shader`, `S80Water.shader`, `S80Glass.shader` |
| Normal Mapping (mapy normalnych) | Każdy materiał ma mapę normalnych wyliczoną z mapy wysokości: fugi cegieł, fale blachy, słoje drewna, spoiny blach poszycia. Fale morza też są liczone jako nachylenie normalnej. | `Tex.cs`, `S80Surface.hlsl`, `S80Water.shader` |
| Roughness Map (mapa chropowatości) | W tej samej teksturze co normalne zapisana jest chropowatość i metaliczność. Od niej zależy ostrość i siła połysku: mokry asfalt i farba błyszczą, rdza i beton są matowe. | `Tex.cs`, `S80Surface.hlsl` |
| Ambient Occlusion (okluzja otoczenia) | Trzy poziomy: zagłębienia zapisane w teksturze, przyciemnienie wierzchołków przy podłożu i przy dolnych krawędziach brył liczone przy budowie siatki, miękkie plamy cienia pod stopami postaci przy bramie. | `Tex.cs`, `Mb.cs`, `Scene2World.cs` (`BuildContactShadows`) |
| Soft Directional Shadows (miękkie cienie kierunkowe) | Słońce o świcie rzuca miękkie cienie z kaskadowej mapy cieni: żuraw, hale, sekcje i ludzie. Cień wygasa płynnie na końcu zasięgu. | `Env.cs` (`Dawn`), `S80Common.hlsl` (`S80SunShadow`), `Assets/Settings/Mobile_RPAsset.asset` |
| Subsurface Scattering (rozpraszanie podpowierzchniowe) | Skóra dłoni i postaci: światło „zawija się” za krawędź cienia i ma tam ciepły, czerwonawy odcień. Wersja uproszczona, bez dodatkowych przebiegów. | `S80Surface.hlsl` |
| Planar Reflection (odbicie planarne) | Morze odbija niebo, chmury i słońce dla promienia odbitego od płaskiego lustra wody. Statki, nabrzeże i drugi brzeg są rysowane drugi raz jako odbicie względem poziomu wody, pofalowane i mieszane z wodą. | `S80Water.shader`, `S80Mirror.shader`, `Scene1World.cs` |
| Water Caustics (kaustyka wody) | Ruchomy wzór światła na ścianach nabrzeża, pirsach i burtach statków tuż nad wodą. | `S80Surface.hlsl` (materiał `SurfaceWater`) |
| Fresnel Rim Light (światło krawędziowe) | Krawędzie brył łapią światło nieba, a o zmierzchu światło lamp. Ten sam współczynnik steruje odbiciem nieba w farbie, szkle i wodzie. | `S80Surface.hlsl`, `S80Glass.shader`, `S80Water.shader` |
| Volumetric Fog (mgła objętościowa, z rozsądkiem) | Mgła wysokościowa liczona wzorem wzdłuż promienia widzenia: gęsta nad wodą i gruntem, rzadsza wyżej, podbarwiona od strony słońca. Bez próbkowania objętości, żeby gogle utrzymały płynność. Przy bramie lampy mają poświaty zwrócone do patrzącego. | `S80Common.hlsl` (`S80FogAmount`), `Scene2World.cs` (`Glow`) |

Dodatkowo obraz przechodzi przez krzywą filmową i lekką korektę barw (spłowiałe kolory, ciepłe światła): `S80Common.hlsl` (`S80Grade`).

## Płynność w goglach

- Postacie są rysowane grupami (instancjami), a ich ruch liczy karta graficzna: `Assets/Scripts/Core/Figures.cs`, `S80Figure.shader`.
- Lampy przy bramie są liczone w wierzchołkach (do 12 lamp), nie w każdym pikselu.
- Duże siatki (stocznia, plac, nabrzeże, dalsza zabudowa) są dzielone na części według kratki, więc kamera i każda kaskada cienia rysują tylko to, co obejmują: `Assets/Scripts/Core/Mb.cs` (`ToChunks`).
- Dalekie postacie są rysowane jako proste sylwetki (około 100 trójkątów zamiast około 500): `Assets/Scripts/Core/Figures.cs` (`DistantFrom`).
- Gdy gogle nie nadążają, aplikacja sama obniża jakość stopniami: najpierw zasięg i liczbę kaskad cienia, potem rozdzielczość obrazu, wygładzanie krawędzi, na końcu wyłącza cień słońca: `Assets/Scripts/Core/App.cs` (`TickQuality`). Liczbę takich obniżeń pokazuje plansza końcowa sceny.
- Błąd w scenie nie zostawia czarnego ekranu: opis błędu pojawia się na planszy przed graczem: `Assets/Scripts/Core/App.cs` (`ShowErrors`).

## Stan sprawdzenia

- Skrypty skompilowano poza edytorem z bibliotekami Unity 6000.7.1f1. Shadery sprawdzono osobnym kompilatorem HLSL z biblioteką URP 17.7, także w trybie rysowania obu oczu naraz.
- Całą grę przeprowadzono poza edytorem na zastępczym silniku, który wykonuje skrypty gry, ale nie rysuje obrazu: obie sceny bez działań gracza i z działaniami, przerwanie przyciskiem B, brak kontrolerów, utrata śledzenia gogli. Przebieg bez błędów programu; każda scena dochodzi do planszy końcowej.
- W tej próbie znaleziono i usunięto dwa źródła przycięć: przygotowanie dźwięków tłumu w chwili wyjścia ludzi (scena 1) oraz zużycie pamięci przy każdym ruchu palców.
- Ułożenie scen, plansz i dłoni obejrzano na próbnych obrazach samych brył (bez shaderów i tekstur): kabina, plac, pochód, brama, tłum, dłonie na gałkach dźwigni i z paczką. Zmierzono też, czy plansze nie zasłaniają się nawzajem, oraz kolejność przycisków: „Dalej” i „Zakończ” są po prawej.
- Wygląd z shaderami, ułożenie dłoni względem prawdziwych kontrolerów i płynność wymagają sprawdzenia w goglach.
