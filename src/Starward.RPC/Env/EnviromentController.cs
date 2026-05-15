// 文件说明：EnviromentController gRPC/服务控制器，接收请求并委托具体服务执行。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Grpc.Core;
using Microsoft.Extensions.Logging;
using Starward.RPC.GameInstall;
using System;
using System.Threading.Tasks;

namespace Starward.RPC.Env;

internal class EnviromentController : Env.EnvBase
{


    private readonly ILogger<EnviromentController> _logger;

    private readonly GameInstallHelper _gameInstallHelper;


    public EnviromentController(ILogger<EnviromentController> logger, GameInstallHelper gameInstallHelper)
    {
        _logger = logger;
        _gameInstallHelper = gameInstallHelper;
    }



    public override Task<RpcServerInfo> GetRpcServerInfo(EmptyMessage request, ServerCallContext context)
    {
        return Task.FromResult(new RpcServerInfo
        {
            ProcessId = Environment.ProcessId,
            ProcessPath = Environment.ProcessPath,
        });
    }



    public override Task<ParentProcessMessage> SetParentProcess(ParentProcessMessage request, ServerCallContext context)
    {
        LifecycleManager.SetParentProcess(request.ProcessId, request.KeepRunningOnExited, request.NoLongerChange);
        var (process, keepRunning, noLongerChange) = LifecycleManager.GetParentProcess();
        return Task.FromResult(new ParentProcessMessage
        {
            ProcessId = process?.Id ?? 0,
            KeepRunningOnExited = keepRunning,
            NoLongerChange = noLongerChange,
        });
    }




    public override Task<EmptyMessage> SetEnviroment(EnviromentMessage request, ServerCallContext context)
    {
        LifecycleManager.SetParentProcess(request.ParentProcessId, request.KeepRunningOnExited);
        _gameInstallHelper.SetRateLimiter(request.DownloadRateLimit);
        return Task.FromResult(new EmptyMessage());
    }



    public override Task<EmptyMessage> StopRpcServer(EmptyMessage request, ServerCallContext context)
    {
        StopProcess();
        return Task.FromResult(new EmptyMessage());
    }


    private static async void StopProcess()
    {
        await Task.Delay(200);
        Environment.Exit(0);
    }



}
