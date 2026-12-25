// Copyright (c) Amer Koleci and Contributors.
// Licensed under the MIT License (MIT). See THIRD-PARTY-NOTICES.md, section 4.
// This file comes from the Vortice.Vulkan sample framework. TASK-0027 moved it
// into this project and changed it. ADR-0017 gives the rules for this project.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Vortice.Vulkan;
using static SDL.SDL3;
using static Vortice.Vulkan.Vulkan;

namespace Client.Vulkan;

// The core of the device: the instance, the physical device, the device and the
// graphics queue (ADR-0025 item 2). With a window, it also holds the presentation to
// that window (Presenter). With no window, it makes no SDL call and needs no present
// support, so a runner with no display can draw into an OffscreenTarget. Until
// TASK-0076 the device took a window and always built the swapchain.
public unsafe sealed class GraphicsDevice : IDisposable
{
    private const string SwapchainExtension = "VK_KHR_swapchain";
    private const string DebugUtilsExtension = "VK_EXT_debug_utils";
    private const string SwapchainColorSpaceExtension = "VK_EXT_swapchain_colorspace";
    private const string ValidationFeaturesExtension = "VK_EXT_validation_features";

    // The version that the shaders need: compile.js compiles them for Vulkan 1.3, which
    // gives SPIR-V 1.6 (finding V9 of the codebase review of 2026-10-13, TASK-0074).
    public static readonly VkVersion RequiredApiVersion = VkVersion.Version_1_3;

    // Each message of the validation layer since the start of the process. A test
    // fails when the count grows (ADR-0025 item 5).
    private static int s_validationMessages;

    // The text of the first messages, so that a test that fails gives them (finding V17
    // of the codebase review of 2026-10-17, TASK-0079). Until TASK-0079 the callback
    // wrote each message to the console only, and a failed image test gave a count.
    // The limit keeps the memory of a long run small; the count goes on after it.
    private const int KeptMessageLimit = 100;
    private static readonly System.Collections.Concurrent.ConcurrentQueue<string> s_keptMessages = new();

    public readonly bool DebugUtils;
    public readonly VkInstance VkInstance;

    // Vortice.Vulkan 3.x has no global function for an instance or a device.
    // Each table below holds the functions of one handle, and each function
    // takes that handle implicitly.
    public readonly VkInstanceApi InstanceApi;
    public readonly VkDeviceApi DeviceApi;

    private readonly VkDebugUtilsMessengerEXT _debugMessenger = VkDebugUtilsMessengerEXT.Null;
    public readonly VkPhysicalDevice PhysicalDevice;
    public readonly VkDevice VkDevice;
    public readonly uint GraphicsFamily;

    // Finding V7 part 1 (R-0030, TASK-0319): the family that presents to the window, or VK_QUEUE_FAMILY_IGNORED with no
    // window; the swapchain shares its images when it differs from the graphics family.
    public readonly uint PresentFamily;
    public readonly VkQueue GraphicsQueue;
    private readonly VkCommandPool _submitPool;

    // A device with no window: enableValidation turns the validation layer on, and
    // synchronizationValidation also turns on its checks of synchronization.
    public GraphicsDevice(string applicationName, bool enableValidation, Window? window, bool synchronizationValidation = false)
    {
        string[] availableInstanceLayers = EnumerateInstanceLayers();
        string[] availableInstanceExtensions = GetInstanceExtensions(null);

        List<string> instanceExtensions = [];
        if (window is not null)
        {
            // The binding of R14c (ADR-0061 item 5) gives the names as a pointer and a count.
            uint count;
            var required = SDL_Vulkan_GetInstanceExtensions(&count);
            for (var index = 0u; required != null && index < count; index++)
                instanceExtensions.Add(System.Runtime.InteropServices.Marshal.PtrToStringUTF8((IntPtr)required[index])!);
        }

        List<string> instanceLayers = enableValidation ? GetOptimalValidationLayers(availableInstanceLayers) : [];
        ValidationEnabled = instanceLayers.Count > 0;

        // The implementation or an enabled layer can give debug utils; the validation
        // layer usually gives it. The messenger needs it (finding V21 of the codebase
        // review of 2026-10-17, TASK-0079). Until TASK-0079 the code read the
        // implementation only, and it made the messenger whenever the layer was on.
        if (availableInstanceExtensions.Contains(DebugUtilsExtension)
            || instanceLayers.Any(layer => GetInstanceExtensions(layer).Contains(DebugUtilsExtension)))
        {
            DebugUtils = true;
            instanceExtensions.Add(DebugUtilsExtension);
        }
        else if (ValidationEnabled)
        {
            Log.Warn($"No {DebugUtilsExtension}: the validation layer writes its messages itself, and no count or text of them is kept.");
        }

        if (window is not null && availableInstanceExtensions.Contains(SwapchainColorSpaceExtension))
            instanceExtensions.Add(SwapchainColorSpaceExtension);

        // Finding V3 of the codebase review of 2026-09-23 (R-0022, TASK-0319): a current loader lists a device that is not
        // fully conformant, as MoltenVK on macOS, only when the instance asks for the portability enumeration. No window
        // ran on macOS by TASK-0319, so this follows the specification and is not proved on that platform.
        var portability = availableInstanceExtensions.Contains(PortabilityEnumerationExtension);
        if (portability)
            instanceExtensions.Add(PortabilityEnumerationExtension);

        // The validation layer gives the extension of its features. Without it the
        // layer cannot turn on its checks of synchronization.
        var synchronization = synchronizationValidation && ValidationEnabled
            && instanceLayers.Any(layer => GetInstanceExtensions(layer).Contains(ValidationFeaturesExtension));
        if (synchronizationValidation && ValidationEnabled && !synchronization)
            throw new InvalidOperationException($"The validation layer does not give {ValidationFeaturesExtension}, so it cannot check the synchronization.");
        if (synchronization)
            instanceExtensions.Add(ValidationFeaturesExtension);
        SynchronizationValidationEnabled = synchronization;

        using var names = new NativeStrings([applicationName, "3DEngine"]);
        using var layerNames = new NativeStrings(instanceLayers);
        using var extensionNames = new NativeStrings(instanceExtensions);

        VkApplicationInfo appInfo = new()
        {
            pApplicationName = names.Pointers[0],
            applicationVersion = new VkVersion(1, 0, 0),
            pEngineName = names.Pointers[1],
            engineVersion = new VkVersion(1, 0, 0),
            apiVersion = VkVersion.Version_1_3
        };

        VkInstanceCreateInfo instanceCreateInfo = new()
        {
            flags = portability ? VkInstanceCreateFlags.EnumeratePortabilityKHR : VkInstanceCreateFlags.None,
            pApplicationInfo = &appInfo,
            enabledLayerCount = layerNames.Count,
            ppEnabledLayerNames = layerNames.Pointers,
            enabledExtensionCount = extensionNames.Count,
            ppEnabledExtensionNames = extensionNames.Pointers
        };

        VkDebugUtilsMessengerCreateInfoEXT debugUtilsCreateInfo = new();
        VkValidationFeatureEnableEXT enabledFeature = VkValidationFeatureEnableEXT.SynchronizationValidation;
        VkValidationFeaturesEXT validationFeatures = new()
        {
            enabledValidationFeatureCount = 1,
            pEnabledValidationFeatures = &enabledFeature,
        };

        if (ValidationEnabled && DebugUtils)
        {
            debugUtilsCreateInfo.messageSeverity = VkDebugUtilsMessageSeverityFlagsEXT.Error | VkDebugUtilsMessageSeverityFlagsEXT.Warning;
            debugUtilsCreateInfo.messageType = VkDebugUtilsMessageTypeFlagsEXT.Validation | VkDebugUtilsMessageTypeFlagsEXT.Performance;
            debugUtilsCreateInfo.pfnUserCallback = &DebugMessengerCallback;

            // The instance reads both structures; the messenger below reads the
            // structure of the messenger alone, whose pNext must stay null.
            instanceCreateInfo.pNext = &debugUtilsCreateInfo;
            if (synchronization)
            {
                validationFeatures.pNext = &debugUtilsCreateInfo;
                instanceCreateInfo.pNext = &validationFeatures;
            }
        }

        VkResult result = vkCreateInstance(&instanceCreateInfo, null, out VkInstance);
        if (result != VkResult.Success)
        {
            throw new InvalidOperationException($"Failed to create vulkan instance: {result}");
        }

        InstanceApi = GetApi(VkInstance);
        // The review of Codex of v0.271 (TASK-0287): each step after the instance can throw, for example at a lost surface,
        // so a throw destroys the surface that no presenter took and disposes what the constructor made. Until TASK-0287 only
        // the path with no device did so, and each failed start of the phone engine left an instance and a surface.
        VkSurfaceKHR surface = VkSurfaceKHR.Null;
        try
        {
            if (ValidationEnabled && DebugUtils)
            {
                InstanceApi.vkCreateDebugUtilsMessengerEXT(&debugUtilsCreateInfo, null, out _debugMessenger).CheckResult();
            }

            // Finding V4 of the codebase review of 2026-09-23 (R-0027, TASK-0319): the line gives the version that the instance
            // asks for and the version that the loader gives; until TASK-0319 it gave the requested version only, as if it
            // were the version of the loader.
            VkVersion loader = vkEnumerateInstanceVersion();
            Log.Info($"Created VkInstance for Vulkan {appInfo.apiVersion.Major}.{appInfo.apiVersion.Minor}; the loader gives {loader.Major}.{loader.Minor}.{loader.Patch}");
            foreach (var layer in instanceLayers)
            {
                Log.Info($"Instance layer '{layer}'");
            }

            foreach (var extension in instanceExtensions)
            {
                Log.Info($"Instance extension '{extension}'");
            }

            surface = window is null ? VkSurfaceKHR.Null : window.CreateSurface(VkInstance);

            // Find physical device, setup queue's and create device.
            uint physicalDevicesCount = 0;
            InstanceApi.vkEnumeratePhysicalDevices(&physicalDevicesCount, null).CheckResult();

            VkPhysicalDevice* physicalDevices = stackalloc VkPhysicalDevice[(int)Math.Max(1, physicalDevicesCount)];
            InstanceApi.vkEnumeratePhysicalDevices(&physicalDevicesCount, physicalDevices).CheckResult();

            List<string> refusals = [];
            for (int i = 0; i < physicalDevicesCount; i++)
            {
                VkPhysicalDevice physicalDevice = physicalDevices[i];

                InstanceApi.vkGetPhysicalDeviceProperties(physicalDevice, out VkPhysicalDeviceProperties checkProperties);
                if (Refusal(InstanceApi, physicalDevice, surface, checkProperties) is { } refusal)
                {
                    refusals.Add($"'{NativeStrings.Read(checkProperties.deviceName)}' {refusal}");
                    continue;
                }

                bool discrete = checkProperties.deviceType == VkPhysicalDeviceType.DiscreteGpu;

                if (discrete || PhysicalDevice.IsNull)
                {
                    PhysicalDevice = physicalDevice;
                    if (discrete)
                    {
                        // If this is discrete GPU, look no further (prioritize discrete GPU)
                        break;
                    }
                }
            }

            // Until TASK-0076 the loop could end with no device, and the next call gave a
            // null handle to Vulkan; the process stopped in native code with no message
            // (R-0030, finding V5).
            if (PhysicalDevice.IsNull)
            {
                throw new InvalidOperationException(
                    $"No Vulkan device of the {physicalDevicesCount} found can draw{(window is null ? "" : " and present to the window")}."
                    + (refusals.Count == 0 ? "" : " " + string.Join("; ", refusals) + "."));
            }

            InstanceApi.vkGetPhysicalDeviceProperties(PhysicalDevice, out VkPhysicalDeviceProperties properties);
            Log.Info($"Vulkan device '{NativeStrings.Read(properties.deviceName)}'");

            var queueFamilies = FindQueueFamilies(InstanceApi, PhysicalDevice, surface);
            GraphicsFamily = queueFamilies.graphicsFamily;
            PresentFamily = queueFamilies.presentFamily;

            HashSet<uint> uniqueQueueFamilies = [queueFamilies.graphicsFamily];
            if (window is not null)
                uniqueQueueFamilies.Add(queueFamilies.presentFamily);

            float priority = 1.0f;
            uint queueCount = 0;
            VkDeviceQueueCreateInfo* queueCreateInfos = stackalloc VkDeviceQueueCreateInfo[2];

            foreach (uint queueFamily in uniqueQueueFamilies)
            {
                queueCreateInfos[queueCount++] = new VkDeviceQueueCreateInfo
                {
                    queueFamilyIndex = queueFamily,
                    queueCount = 1,
                    pQueuePriorities = &priority
                };
            }

            // V3 (TASK-0319): a device that gives the portability subset must enable it.
            using var deviceExtensionNames = new NativeStrings(DeviceExtensions(window is not null, GetDeviceExtensions(InstanceApi, PhysicalDevice)));

            VkDeviceCreateInfo deviceCreateInfo = new()
            {
                queueCreateInfoCount = queueCount,
                pQueueCreateInfos = queueCreateInfos,
                enabledExtensionCount = deviceExtensionNames.Count,
                ppEnabledExtensionNames = deviceExtensionNames.Pointers,
                pEnabledFeatures = null,
            };

            result = InstanceApi.vkCreateDevice(PhysicalDevice, &deviceCreateInfo, null, out VkDevice);
            if (result != VkResult.Success)
                throw new Exception($"Failed to create Vulkan Logical Device, {result}");

            DeviceApi = GetApi(VkInstance, VkDevice);

            DeviceApi.vkGetDeviceQueue(queueFamilies.graphicsFamily, 0, out GraphicsQueue);

            VkCommandPoolCreateInfo submitPoolInfo = new()
            {
                flags = VkCommandPoolCreateFlags.Transient,
                queueFamilyIndex = GraphicsFamily,
            };
            DeviceApi.vkCreateCommandPool(&submitPoolInfo, null, out _submitPool).CheckResult();

            if (window is not null)
            {
                DeviceApi.vkGetDeviceQueue(queueFamilies.presentFamily, 0, out VkQueue presentQueue);
                Presenter = new Presenter(this, surface, window, presentQueue);
            }
        }
        catch
        {
            if (Presenter is null && surface != VkSurfaceKHR.Null)
                InstanceApi.vkDestroySurfaceKHR(surface);
            Dispose();
            throw;
        }
    }

    // The presentation to the window, or null for a device with no window.
    public Presenter? Presenter { get; }

    // True when the validation layer is on.
    public bool ValidationEnabled { get; }

    // True when the validation layer also checks the synchronization.
    public bool SynchronizationValidationEnabled { get; }

    // The count of the messages of the validation layer in this process.
    public static int ValidationMessageCount => Volatile.Read(ref s_validationMessages);

    // The text of the first messages of the validation layer in this process, in their
    // order, with their severity: at most KeptMessageLimit.
    public static IReadOnlyList<string> ValidationMessages => [.. s_keptMessages];

    public void Dispose()
    {
        if (VkDevice.IsNotNull)
        {
            // Don't release anything until the GPU is completely idle. Finding E192 of the codebase review of 2026-11-08
            // (TASK-0296) and the review of Codex of v0.272: on a lost device the wait fails, and the objects go in each
            // case, as Vulkan permits after a loss. Until TASK-0296 the wait threw, the device and the instance stayed, and
            // in the catch of the constructor the new exception replaced the first one, which the guard of the phone reads.
            _ = DeviceApi.vkDeviceWaitIdle();

            Presenter?.Dispose();

            if (_submitPool != VkCommandPool.Null)
                DeviceApi.vkDestroyCommandPool(_submitPool);

            DeviceApi.vkDestroyDevice();
        }

        if (_debugMessenger != VkDebugUtilsMessengerEXT.Null)
        {
            InstanceApi.vkDestroyDebugUtilsMessengerEXT(_debugMessenger);
        }

        if (VkInstance != VkInstance.Null)
        {
            InstanceApi.vkDestroyInstance();
        }
    }

    // A shader module of one SPIR-V module. The caller destroys it after it creates
    // the pipelines that use it (TASK-0069; ADR-0017 said that R3 writes this
    // helper again).
    public VkShaderModule CreateShaderModule(byte[] spirv)
    {
        if (!ShaderLibrary.HasSpirvHeader(spirv))
            throw new ArgumentException("The bytes are not a SPIR-V module.", nameof(spirv));

        DeviceApi.vkCreateShaderModule((ReadOnlySpan<byte>)spirv, null, out VkShaderModule module).CheckResult();
        return module;
    }

    // The index of a memory type of this device that the bits permit and that has
    // each wanted property (MemoryTypes.Find).
    public uint FindMemoryType(uint permittedTypeBits, VkMemoryPropertyFlags wanted)
    {
        InstanceApi.vkGetPhysicalDeviceMemoryProperties(PhysicalDevice, out VkPhysicalDeviceMemoryProperties properties);
        var typeProperties = new VkMemoryPropertyFlags[properties.memoryTypeCount];
        for (var index = 0; index < typeProperties.Length; index++)
            typeProperties[index] = properties.memoryTypes[index].propertyFlags;

        var found = MemoryTypes.Find(permittedTypeBits, typeProperties, wanted);
        return found >= 0
            ? (uint)found
            : throw new InvalidOperationException($"No memory type of the device has the properties {wanted}.");
    }

    public void WaitIdle()
    {
        DeviceApi.vkDeviceWaitIdle().CheckResult();
    }

    // Records one command buffer, submits it to the graphics queue, and waits until
    // the device ends it (TASK-0076, for the offscreen target).
    public void Submit(Action<VkCommandBuffer> record)
    {
        DeviceApi.vkAllocateCommandBuffer(_submitPool, out VkCommandBuffer cmd).CheckResult();
        DeviceApi.vkCreateFence(VkFenceCreateFlags.None, out VkFence fence).CheckResult();
        try
        {
            VkCommandBufferBeginInfo beginInfo = new() { flags = VkCommandBufferUsageFlags.OneTimeSubmit };
            DeviceApi.vkBeginCommandBuffer(cmd, &beginInfo).CheckResult();
            record(cmd);
            DeviceApi.vkEndCommandBuffer(cmd).CheckResult();

            VkSubmitInfo submitInfo = new()
            {
                commandBufferCount = 1u,
                pCommandBuffers = &cmd,
            };
            DeviceApi.vkQueueSubmit(GraphicsQueue, submitInfo, fence).CheckResult();
            DeviceApi.vkWaitForFences(fence, true, ulong.MaxValue).CheckResult();
        }
        finally
        {
            DeviceApi.vkDestroyFence(fence);
            DeviceApi.vkFreeCommandBuffers(_submitPool, cmd);
        }
    }

    #region Private Methods
    // V4 (R-0027, TASK-0319): the validation layer of Khronos, or none. Until TASK-0319 about twenty lines fell back to
    // the LunarG and Google layers, which the current SDKs do not ship.
    private static List<string> GetOptimalValidationLayers(string[] availableLayers)
        => availableLayers.Contains(ValidationLayer) ? [ValidationLayer] : [];

    private const string ValidationLayer = "VK_LAYER_KHRONOS_validation";

    // The reason that a device cannot serve, or null. Each device needs a graphics
    // queue, the version of the shaders, and the depth format as an attachment of an
    // optimal image (V9). With a surface, a device must also present to it and have the
    // extension of the swapchain (R-0030, finding V5).
    private static string? Refusal(VkInstanceApi api, VkPhysicalDevice physicalDevice, VkSurfaceKHR surface, VkPhysicalDeviceProperties properties)
    {
        var checkQueueFamilies = FindQueueFamilies(api, physicalDevice, surface);
        if (checkQueueFamilies.graphicsFamily == VK_QUEUE_FAMILY_IGNORED)
            return "has no graphics queue";

        VkVersion version = properties.apiVersion;
        if (version < RequiredApiVersion)
            return $"gives Vulkan {version.Major}.{version.Minor}, and the shaders need {RequiredApiVersion.Major}.{RequiredApiVersion.Minor}";

        api.vkGetPhysicalDeviceFormatProperties(physicalDevice, DepthBuffer.Format, out VkFormatProperties depth);
        if ((depth.optimalTilingFeatures & VkFormatFeatureFlags.DepthStencilAttachment) == 0)
            return $"has no depth attachment of the format {DepthBuffer.Format}";

        if (surface == VkSurfaceKHR.Null)
            return null;

        if (checkQueueFamilies.presentFamily == VK_QUEUE_FAMILY_IGNORED)
            return "cannot present to the window";

        if (!GetDeviceExtensions(api, physicalDevice).Contains(SwapchainExtension))
            return $"has no {SwapchainExtension}";

        SwapChainSupportDetails swapChainSupport = SwapChainSupport.QuerySwapChainSupport(api, physicalDevice, surface);
        return swapChainSupport.Formats.IsEmpty || swapChainSupport.PresentModes.IsEmpty
            ? "gives no format or no present mode for the window"
            : null;
    }

    [UnmanagedCallersOnly]
    private static uint DebugMessengerCallback(VkDebugUtilsMessageSeverityFlagsEXT messageSeverity,
        VkDebugUtilsMessageTypeFlagsEXT messageTypes,
        VkDebugUtilsMessengerCallbackDataEXT* pCallbackData,
        void* userData)
    {
        var number = Interlocked.Increment(ref s_validationMessages);

        string message = NativeStrings.Read(pCallbackData->pMessage);
        if (number <= KeptMessageLimit)
            s_keptMessages.Enqueue($"{messageSeverity} {messageTypes}: {message}");
        if (messageTypes == VkDebugUtilsMessageTypeFlagsEXT.Validation)
        {
            if (messageSeverity == VkDebugUtilsMessageSeverityFlagsEXT.Error)
            {
                Log.Error($"[Vulkan]: Validation: {messageSeverity} - {message}");
            }
            else if (messageSeverity == VkDebugUtilsMessageSeverityFlagsEXT.Warning)
            {
                Log.Warn($"[Vulkan]: Validation: {messageSeverity} - {message}");
            }

            Debug.WriteLine($"[Vulkan]: Validation: {messageSeverity} - {message}");
        }
        else
        {
            if (messageSeverity == VkDebugUtilsMessageSeverityFlagsEXT.Error)
            {
                Log.Error($"[Vulkan]: {messageSeverity} - {message}");
            }
            else if (messageSeverity == VkDebugUtilsMessageSeverityFlagsEXT.Warning)
            {
                Log.Warn($"[Vulkan]: {messageSeverity} - {message}");
            }

            Debug.WriteLine($"[Vulkan]: {messageSeverity} - {message}");
        }

        return VK_FALSE;
    }

    // The graphics family, and the family that presents to the surface. With no
    // surface, the present family is VK_QUEUE_FAMILY_IGNORED.
    static (uint graphicsFamily, uint presentFamily) FindQueueFamilies(
        VkInstanceApi api, VkPhysicalDevice device, VkSurfaceKHR surface)
    {
        // 3.x returns no span. Ask for the count, then fill an array of that size.
        api.vkGetPhysicalDeviceQueueFamilyProperties(device, out uint queueFamilyCount);
        VkQueueFamilyProperties[] queueFamilies = new VkQueueFamilyProperties[queueFamilyCount];
        api.vkGetPhysicalDeviceQueueFamilyProperties(device, queueFamilies);

        var graphics = new bool[queueFamilies.Length];
        var present = new bool[queueFamilies.Length];
        for (uint i = 0; i < queueFamilies.Length; i++)
        {
            graphics[i] = (queueFamilies[i].queueFlags & VkQueueFlags.Graphics) != VkQueueFlags.None;
            if (surface != VkSurfaceKHR.Null)
            {
                // The review of Codex of v0.271 (TASK-0287): a lost surface gives ErrorSurfaceLostKHR here, and the check
                // throws it, so the host ends the engine as in the background; until TASK-0287 the result was ignored, the
                // device counted as one that cannot present, and the start ended with no device.
                api.vkGetPhysicalDeviceSurfaceSupportKHR(device, i, surface, out VkBool32 presentSupport).CheckResult();
                present[i] = presentSupport;
            }
        }

        return ChooseQueueFamilies(graphics, present, surface != VkSurfaceKHR.Null);
    }

    // Finding V7 of the codebase review of 2026-09-30, part 1 (R-0030, TASK-0319): one family that draws and presents comes
    // first, so the swapchain keeps exclusive images; else the first family of each kind, and the swapchain shares its
    // images. Until TASK-0319 the search could stop at two families when a later family did both.
    public static (uint graphicsFamily, uint presentFamily) ChooseQueueFamilies(IReadOnlyList<bool> graphics, IReadOnlyList<bool> present, bool surface)
    {
        for (var i = 0; i < graphics.Count; i++)
        {
            if (graphics[i] && (!surface || present[i]))
                return ((uint)i, surface ? (uint)i : VK_QUEUE_FAMILY_IGNORED);
        }

        var first = Enumerable.Range(0, graphics.Count).FirstOrDefault(i => graphics[i], -1);
        var presenting = surface ? Enumerable.Range(0, present.Count).FirstOrDefault(i => present[i], -1) : -1;
        return (first < 0 ? VK_QUEUE_FAMILY_IGNORED : (uint)first, presenting < 0 ? VK_QUEUE_FAMILY_IGNORED : (uint)presenting);
    }

    // V3 (R-0022, TASK-0319): the extensions of the device: the swapchain for a window, and the portability subset when the
    // device gives it, as the specification asks of a device that is not fully conformant.
    public static string[] DeviceExtensions(bool window, IReadOnlyCollection<string> available)
        => [.. window ? [SwapchainExtension] : Array.Empty<string>(), .. available.Contains(PortabilitySubsetExtension) ? [PortabilitySubsetExtension] : Array.Empty<string>()];

    // V3 (TASK-0319): the names of the two extensions of portability.
    public const string PortabilityEnumerationExtension = "VK_KHR_portability_enumeration";
    public const string PortabilitySubsetExtension = "VK_KHR_portability_subset";
    #endregion

    private static readonly Lazy<bool> s_isSupported = new(CheckIsSupported);

    public static bool IsSupported() => s_isSupported.Value;

    private static bool CheckIsSupported()
    {
        try
        {
            VkResult result = vkInitialize();
            if (result != VkResult.Success)
                return false;

            uint propCount;
            result = vkEnumerateInstanceExtensionProperties(&propCount, null);
            if (result != VkResult.Success)
            {
                return false;
            }

            // We require Vulkan 1.1 or higher
            VkVersion version = vkEnumerateInstanceVersion();
            if (version < VkVersion.Version_1_1)
                return false;

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string[] EnumerateInstanceLayers()
    {
        if (!IsSupported())
        {
            return [];
        }

        uint count = 0;
        VkResult result = vkEnumerateInstanceLayerProperties(&count, null);
        if (result != VkResult.Success || count == 0)
        {
            return [];
        }

        VkLayerProperties[] props = new VkLayerProperties[(int)count];
        vkEnumerateInstanceLayerProperties(props).CheckResult();

        string[] layers = new string[count];
        for (int i = 0; i < count; i++)
        {
            fixed (byte* pLayerName = props[i].layerName)
            {
                layers[i] = NativeStrings.Read(pLayerName);
            }
        }

        return layers;
    }

    // The instance extensions of the implementation, or of one layer.
    private static string[] GetInstanceExtensions(string? layer)
    {
        if (!IsSupported())
        {
            return [];
        }

        using var layerName = new NativeStrings(layer is null ? [] : [layer]);
        byte* pLayerName = layer is null ? null : layerName.First;

        uint count = 0;
        VkResult result = vkEnumerateInstanceExtensionProperties(pLayerName, &count, null);
        if (result != VkResult.Success || count == 0)
        {
            return [];
        }

        VkExtensionProperties* props = stackalloc VkExtensionProperties[(int)count];
        vkEnumerateInstanceExtensionProperties(pLayerName, &count, props).CheckResult();

        string[] extensions = new string[count];
        for (int i = 0; i < count; i++)
        {
            extensions[i] = NativeStrings.Read(props[i].extensionName);
        }

        return extensions;
    }

    private static string[] GetDeviceExtensions(VkInstanceApi api, VkPhysicalDevice physicalDevice)
    {
        uint count = 0;
        api.vkEnumerateDeviceExtensionProperties(physicalDevice, null, &count, null).CheckResult();
        if (count == 0)
            return [];

        var props = new VkExtensionProperties[count];
        string[] extensions = new string[count];
        fixed (VkExtensionProperties* pProps = props)
        {
            api.vkEnumerateDeviceExtensionProperties(physicalDevice, null, &count, pProps).CheckResult();
            for (int i = 0; i < count; i++)
            {
                extensions[i] = NativeStrings.Read(pProps[i].extensionName);
            }
        }

        return extensions;
    }
}
