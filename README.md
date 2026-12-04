# DCNLLS
An all in one development framework for Godot, featuring a Developer Console, Lobby system, a blueprint based visual logic system with an ECS like setup, a level manager and many more utilities to ease development.

# Features

## The Lobby
The Lobby class is a singleton which should be fairly self explanatory, it abstracts the connections between peers into `PlayerInfo`s allowing for players and programmers to easily create and join lobbies. 
The lobby system in DCNLLS is extensible, allowing you to to customize the behavior of the creation, joining, leaving and discovering of lobbies to your needs. The lobby also does not identify players by their peer id, instead using a unique u32 identifier for each player which gets associated with their peer id. This system allows multiple players from a single peer to join, advanced usages of this allow for things like split screen local play to interact with online multiplayer segments or bots who simulate real players. The lobby also tracks player latency, the time that has passed since the creation of the lobby, and more.

## Developer Console
DCNLLS has a very powerful yet easy to use Developer Console. The Developer Console supports all the features you would expect, featuring a config variable system(with support for client side vs server side variables), single line registering of commands via `Callable.From()`, and custom extensions which allow custom command behavior. DCNLLS comes with a large number of commands out of the box for Cheats, creating/joining/leaving a lobby, managing game settings like resolution and graphical quality, and much more.

## Levels
DCNLLS has a fairly high level and easy to use level system. The loaded level is automatically synced between players, and the loading of the level is conveniently handled for you on a separate thread with the `LoadMaster` and `LevelRoot` nodes. "Sub levels" can also be loaded by logic, allowing you to during the loading sequence add additional scenes as children of the `LevelRoot`. This can for example be used to have different game modes on a level.

## Blueprint Logic System
Blueprint's are a critical feature of DCNLLS, a blueprint is an push based graph of nodes which can share data between and send events to each other. The Blueprint Logic System is broken down into 2 parts: At the lowest level you have Entities which are small data structures with a series of property and event inputs/outputs. The property ports on an entity allow it to receive and send data to other entities, and the event ports allow it to send updates(which can optionally have a player identifier attached to them). Containing them are Blueprints, which contain all of the connections between all of the entities. Blueprints themselves can also have property and event ports, and can be used as entities in other blueprints or interacted with by nodes in the SceneTree(via BlueprintComponent). With blueprints, you can create small entities which when connected together can create complex behaviors with minimal effort.

## Utilities
There are also a wide variety of development utilities ranging from serialization helpers to various extensions which help make development less tedious. Namely, we have RayCaster which is a static class for quick and simple raycasting, ProfileOptions for easily allowing players to store and manage their game settings, reflection cache, version control utilities, and more.
