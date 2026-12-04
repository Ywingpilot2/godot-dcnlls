# DCNLLS
An all in one development framework for Godot, featuring a Developer Console, Lobby system, a blueprint based visual logic system with an ECS like setup, a level manager and many more utilities to ease development.

# Features

## The Lobby
The Lobby class is a singleton which should be fairly self explanatory, it abstracts the connections between peers into `PlayerInfo`s allowing for players and programmers to easily create and join lobbies. 

A lobby is created by a class derived from `BaseLobbyRoom`, for example `LanLobbyRoom`, which constructs the `MultiplayerPeer` and handles everything relating to getting the available lobbies, connecting, and disconnecting. This abstraction allows the Lobby system to dynamically work with multiple kinds of MultiplayerPeer's and different networking systems. For example, a game could be published to the Epic Games store and use EOGS, then on steam and use Steam Sockets, then on Itch.io the game could use Lan. The Lobby class itself from there handles everything relating to sharing info on players.

This leads us to discuss how Players are abstracted. Instead of identifying players by their peer id, we instead have a unique u32 identifier for each player. This allows us to have multiple players connecting from a single peer, allowing split screen local multiplayer operating with network multiplayer at the same time. This also allows us to spawn "bots" or fake players on the server using `Lobby.BotCount` or `Lobby.AddBot(string name)`.

When a player joins a server they send their `PlayerInfo` to the server and the server, after some authentication, sends an array of `PlayerInfo`s back to the client. Once the new `PlayerInfo` is registered on the server, it also informs other clients connected of the new `PlayerInfo`. Depending on how the current level was loaded, the server might also tell the new player to load into the server's currently loaded level. 
