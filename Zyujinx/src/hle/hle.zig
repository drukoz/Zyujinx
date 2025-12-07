// HLE (High Level Emulation) module root
// Exports all HLE subsystems for Nintendo Switch emulation

pub const filesystem = struct {
    pub usingnamespace @import("filesystem/vfs.zig");
    pub const romfs = @import("filesystem/romfs.zig");
    pub const save_data = @import("filesystem/save_data.zig");
    pub const content = @import("filesystem/content.zig");
    pub const exefs = @import("filesystem/exefs.zig");
    pub const nso = @import("filesystem/nso.zig");
};

pub const game_loader = @import("game_loader.zig");

pub const service_init = @import("service_init.zig");

pub const svc = struct {
    pub const memory = @import("svc/memory.zig");
    pub const threading = @import("svc/threading.zig");
    pub const ipc = @import("svc/ipc.zig");
    pub const timers = @import("svc/timers.zig");
    pub const SvcHandler = @import("svc_handler.zig").SvcHandler;
};

pub const kernel = struct {
    pub usingnamespace @import("kernel/kernel.zig");
};

pub const services = struct {
    pub const sm = struct {
        pub const ServiceManager = @import("services/sm/service_manager.zig").ServiceManager;
        pub const Service = @import("services/sm/service_manager.zig").Service;
        pub const ResultCode = @import("services/sm/service_manager.zig").ResultCode;
        pub const ServiceName = @import("services/sm/service_manager.zig").ServiceName;
        pub const ServiceNameLength = @import("services/sm/service_manager.zig").ServiceNameLength;
    };

    pub const am = struct {
        pub const AppletManager = @import("services/am/applet_manager.zig").AppletManager;
        pub const Applet = @import("services/am/applet_manager.zig").Applet;
        pub const AppletType = @import("services/am/applet_manager.zig").AppletType;
        pub const ApplicationState = @import("services/am/applet_manager.zig").ApplicationState;
        pub const OperationMode = @import("services/am/applet_manager.zig").OperationMode;
    };

    pub const hid = struct {
        pub const HidManager = @import("services/hid/hid_manager.zig").HidManager;
        pub const ControllerType = @import("services/hid/hid_manager.zig").ControllerType;
        pub const ControllerState = @import("services/hid/hid_manager.zig").ControllerState;
    };

    pub const nifm = struct {
        pub const NetworkManager = @import("services/nifm/network_manager.zig").NetworkManager;
        pub const NetworkState = @import("services/nifm/network_manager.zig").NetworkState;
    };

    pub const time = struct {
        pub const TimeManager = @import("services/time/time_manager.zig").TimeManager;
        pub const ClockType = @import("services/time/time_manager.zig").ClockType;
    };

    pub const set = struct {
        pub const SettingsManager = @import("services/set/settings_manager.zig").SettingsManager;
        pub const LanguageCode = @import("services/set/settings_manager.zig").LanguageCode;
        pub const RegionCode = @import("services/set/settings_manager.zig").RegionCode;
    };

    pub const pl = struct {
        pub const FontManager = @import("services/pl/font_manager.zig").FontManager;
        pub const SharedFontType = @import("services/pl/font_manager.zig").SharedFontType;
    };

    pub const vi = struct {
        pub const DisplayManager = @import("services/vi/display_manager.zig").DisplayManager;
        pub const Display = @import("services/vi/display_manager.zig").Display;
        pub const DisplayState = @import("services/vi/display_manager.zig").DisplayState;
        pub const ScalingMode = @import("services/vi/display_manager.zig").ScalingMode;
    };

    pub const nvdrv = struct {
        pub const NvDrvManager = @import("services/nvdrv/nvdrv.zig").NvDrvManager;
        pub const NvDevice = @import("services/nvdrv/nvdrv.zig").NvDevice;
        pub const IoctlCommand = @import("services/nvdrv/nvdrv.zig").IoctlCommand;
        pub const IoctlResult = @import("services/nvdrv/nvdrv.zig").IoctlResult;
    };
};

pub const account = struct {
    pub const AccountManager = @import("account/account_manager.zig").AccountManager;
    pub const UserProfile = @import("account/account_manager.zig").UserProfile;
    pub const UserId = @import("account/account_manager.zig").UserId;
};

// Re-export common types for convenience
pub const Result = svc.memory.Result;
pub const VirtualFileSystem = filesystem.VirtualFileSystem;
pub const RomFs = filesystem.romfs.RomFs;
pub const SaveDataManager = filesystem.save_data.SaveDataManager;
pub const ContentManager = filesystem.content.ContentManager;

// Kernel types
pub const KernelContext = kernel.KernelContext;
pub const TickSource = kernel.TickSource;
pub const Process = kernel.Process;
pub const Thread = kernel.Thread;
pub const HandleTable = kernel.HandleTable;

// Service types
pub const ServiceManager = services.sm.ServiceManager;
pub const AppletManager = services.am.AppletManager;
pub const HidManager = services.hid.HidManager;
pub const NetworkManager = services.nifm.NetworkManager;
pub const TimeManager = services.time.TimeManager;
pub const SettingsManager = services.set.SettingsManager;
pub const FontManager = services.pl.FontManager;
pub const DisplayManager = services.vi.DisplayManager;
pub const AccountManager = account.AccountManager;

test "HLE module imports" {
    const std = @import("std");
    _ = std;

    // Verify all submodules can be imported
    _ = filesystem.romfs;
    _ = filesystem.save_data;
    _ = filesystem.content;
    _ = svc.memory;
    _ = svc.threading;
    _ = svc.ipc;
    _ = svc.timers;
    _ = kernel;
    _ = services;
    _ = account;
}

test {
    // Import all test files
    @import("std").testing.refAllDecls(@This());
    _ = @import("integration_tests.zig");
}
