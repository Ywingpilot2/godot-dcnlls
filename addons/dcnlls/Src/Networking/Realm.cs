namespace DCNLLS.Networking;

public enum Realm
{
    Client = 0,
    Server = 1,
    ClientAndServer = 2
}

public static class RealmExtensions
{
    public static bool IsServer(this Realm realm) => realm is Realm.Server or Realm.ClientAndServer;
    public static bool IsClient(this Realm realm) => realm is Realm.Client or Realm.ClientAndServer;
}