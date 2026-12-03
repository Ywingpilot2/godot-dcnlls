using System;
using System.Collections.Generic;
using System.Linq;
using DCNLLS.Collections;
using DCNLLS.Developer;
using Godot;

namespace DCNLLS.Networking.LobbyManagement;

public partial class ConnectionMonitor : Node
{
    private const int CONNECTION_STABILITY_TEST_AMOUNT = 32;
    private ulong TimeBetweenTests => DeveloperConsole.GetConvar("LatencyTestCooldownMs", 800ul);
    private const ulong TEST_TIMEOUT = 2500;
    private const int MAX_HISTORY = 50;
    
    public ulong Latency { get; private set; }
    public long DeltaLatency { get; private set; }
    public long LatencyVariance { get; private set; }
    public double PacketLossPercentage { get; private set; }
    
    public ulong MeanLatency { get; private set; }
    public long MeanLatencyVariance { get; private set; }
    
    public ulong MaxLatency { get; private set; }
    public long MaxLatencyVariance { get; private set; }

    private NativeList<ulong> _allLatencies = new NativeList<ulong>();
    
    private ulong _packetSendAttempts;
    private int _packetAttemptsRecieved;

    private bool _testActive;
    private ulong _testEndTime;
    private ulong _testStartTime;
    private readonly ulong[] _latencies = new ulong[9];

    public override void _Ready()
    {
        Multiplayer.ServerDisconnected += Reset;
        Multiplayer.ConnectedToServer += Reset;
    }

    public void Reset()
    {
        _testActive = false;
        _testEndTime = Time.GetTicksMsec();
        _allLatencies.Clear();
        
        PacketLossPercentage = 0;
        Latency = 0;
        LatencyVariance = 0;
        
        MeanLatency = 0;
        MeanLatencyVariance = 0;
        MaxLatency = 0;
    }

    public override void _Process(double delta)
    {
        if (!Lobby.IsNetworkConnected() || Multiplayer.IsServer())
            return;
        
        if (Multiplayer.MultiplayerPeer.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Connecting)
            return;

        if (!_testActive)
        {
            if (Time.GetTicksMsec() - _testStartTime > TimeBetweenTests)
            {
                //GD.Print("Beginning connection test");
                _testActive = true;
                _testStartTime = Time.GetTicksMsec();
                _packetSendAttempts = 0;
                _packetAttemptsRecieved = 0;
                
                SendTestPackets();
            }
        }
        else if (Time.GetTicksMsec() - _testStartTime > TEST_TIMEOUT)
        {
            //GD.Print("Test timed out");
            FinishPacketTest(_testStartTime);
        }
    }

    private void SendTestPackets()
    {
        for (int i = 0; i < CONNECTION_STABILITY_TEST_AMOUNT; i++)
        {
            _packetSendAttempts++;
            RpcId(1, MethodName.SendPacket, i, _testStartTime);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void SendPacket(int count, ulong testTime)
    {
        RpcId(Multiplayer.GetRemoteSenderId(), MethodName.ReplyPacket);
        if (count == CONNECTION_STABILITY_TEST_AMOUNT) // this is the last message
        {
            RpcId(Multiplayer.GetRemoteSenderId(), MethodName.FinishPacketTest, testTime);
        }
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void ReplyPacket()
    {
        if (_packetAttemptsRecieved < _latencies.Length)
        {
            _latencies[_packetAttemptsRecieved] = Time.GetTicksMsec() - _testStartTime;
        }
        
        _packetAttemptsRecieved++;
    }

    [Rpc(TransferMode = MultiplayerPeer.TransferModeEnum.Unreliable)]
    private void FinishPacketTest(ulong testTime)
    {
        if (!_testActive || testTime != _testStartTime)
            return;
        
        _testEndTime = Time.GetTicksMsec();
        _testActive = false;
        PacketLossPercentage = 1 - (((double)_packetAttemptsRecieved) / _packetSendAttempts);
        ulong[] sorted = [.. _latencies.OrderDescending()];
        foreach (ulong latency in sorted)
        {
            MaxLatency = Math.Max(latency, MaxLatency);
        }
        
        (ulong, long) meanVariance = MeanVariance(sorted);
        ulong avgLatency = meanVariance.Item1;
        
        bool sign = false;
        ulong avgDiff;
        if (avgLatency < Latency)
        {
            avgDiff = Latency - avgLatency;
            sign = true;
        }
        else
        {
            avgDiff = avgLatency - Latency;
        }
        
        DeltaLatency = (long)avgDiff;
        if (sign)
            DeltaLatency = -DeltaLatency;
        
        Latency = avgLatency;
        LatencyVariance = meanVariance.Item2;
        MaxLatencyVariance = Math.Max(Math.Abs(LatencyVariance), MaxLatencyVariance);
        
        _allLatencies.AddRange(sorted);
        while (_allLatencies.Count > MAX_HISTORY)
        {
            _allLatencies.RemoveAt(0);
        }

        _allLatencies = [.. _allLatencies.OrderDescending()];
        meanVariance = MeanVariance(_allLatencies);
        MeanLatency = meanVariance.Item1;
        MeanLatencyVariance = meanVariance.Item2;
    }

    private (ulong mean, long variance) MeanVariance(IList<ulong> sorted)
    {
        ulong midPoint = sorted[sorted.Count / 2];
        ulong totalLatency = 0;
        
        foreach (ulong latency in  sorted)
        {
            if (latency > midPoint * 2 && latency > 20)
                continue;
            else
                totalLatency += latency;
        }

        ulong mean = totalLatency / (ulong)sorted.Count;

        long deviationSquare = 0;
        foreach (ulong latency in sorted)
        {
            if (latency > midPoint * 2 && latency > 20)
                continue;
            
            ulong diff;
            bool sign = false;
            if (latency < Latency)
            {
                diff = Latency - latency;
                sign = true;
            }
            else
            {
                diff = latency - Latency;
            }

            long diffSigned;
            if (sign)
                diffSigned = -((long)diff);
            else
                diffSigned = (long)diff;
            
            deviationSquare += diffSigned * diffSigned;
        }
        
        // Possible precision issues
        return (mean, (long)Mathf.Sqrt(deviationSquare / sorted.Count));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void SendPacketTestResults(ulong latency, double packetLoss)
    {
        NativeList<PlayerInfo> players = Lobby.GetPlayersOnNetwork(Multiplayer.GetRemoteSenderId());
        foreach (PlayerInfo player in players)
        {
            player.Latency = latency;
            player.PacketLoss = packetLoss;
        }
    }
}