# Virtuell kompetensutveckling i lågaffektivt bemötande

Detta projekt är en VR-baserad kompetensutveckling där användaren får träna lågaffektivt bemötande och ledarskap i simulerade scenarion. Genom att prata med virtuella karaktärer i en VR-miljö kan användaren testa olika sätt att agera, formulera sig och leda situationer som kan uppstå.

Målet är att skapa en trygg träningsmiljö där spelaren kan öva på att möta stress, motstånd och utmanande beteenden med lugn, tydlighet och respekt. Träningen fokuserar på att minska affektnivå, förebygga eskalering och välja ett bemötande som hjälper situationen framåt.

## Projektöversikt

Projektet består av två huvudsakliga delar:

- [`unity_client`](./unity_client/) - Unity-projektet som innehåller VR-miljön.
- [`intent_analysis_api`](./intent_analysis_api/) - Azure-baserad backend som tar emot användarens röst, transkriberar talet och analyserar intentionen i svaret.

## Hur det fungerar

1. Användaren befinner sig i ett VR-scenario och möter en situation som kräver lågaffektivt bemötande och ett medvetet ledarskapsbeslut.
2. Användaren svarar med sin röst.
3. Unity-klienten skickar ljudet till backendtjänsten.
4. Backend använder Azure Speech Service för att transkribera talet.
5. Backend använder Azure OpenAI för att analysera svarets intention.
6. Unity-klienten använder analysen för att driva scenariot vidare.

## Unity-klient

Unity-projektet finns i [`unity_client`](./unity_client/).

## Backend

Backend finns i [`intent_analysis_api`](./intent_analysis_api/).

## Kom igång

Vidare instruktioner finns i respektive mapp.