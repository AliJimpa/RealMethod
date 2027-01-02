using System;
using UnityEngine;

namespace RealMethod
{
    /// <summary>
    /// The foundational runtime core of the RealMethod framework.
    /// Provides the minimal infrastructure required for all higher-level systems,
    /// including lightweight dependency injection and the base module/manager pipeline.
    /// 
    /// This class does not implement gameplay logic and is not intended to be used
    /// directly by typical developers. Instead, it serves as the internal root that
    /// powers <see cref="Scope"/>, <see cref="Game"/>Scope, and <see cref="World"/>Scope.
    /// 
    /// Responsibilities:
    /// • Acts as the DI root for registering and resolving services.
    /// • Provides the shared base for all game modules and managers.
    /// • Defines internal lifecycle hooks used by all scopes.
    /// 
    /// Regular users normally interact only with GameScope or WorldScope,
    /// while RealKernel remains an internal framework component.
    /// </summary>
    public abstract class Kernel : MonoBehaviour
    {
        private static ServiceLocator _serviceLocator;
        private static DependencyInjection _dependencyInjection;
        private static EventBus _eventBus;


        // GameModules
        protected static ServiceLocator Services
        {
            get
            {
                if (_serviceLocator == null)
                {
                    _serviceLocator = new ServiceLocator();
                    _serviceLocator.Setup();
                }
                return _serviceLocator;
            }
        }
        protected static DependencyInjection DInjection
        {
            get
            {
                if (_dependencyInjection == null)
                {
                    _dependencyInjection = new DependencyInjection();
                    _dependencyInjection.Setup();
                }
                return _dependencyInjection;
            }
        }
        protected static EventBus EventBus
        {
            get
            {
                if (_eventBus == null)
                {
                    _eventBus = new EventBus();
                    _eventBus.Setup();
                }
                return _eventBus;
            }
        }

        protected static void ClearKernel()
        {
            if (_serviceLocator != null)
            {
                ((IDisposable)_serviceLocator).Dispose();
                _serviceLocator = null;
            }
            if (_dependencyInjection != null)
            {
                ((IDisposable)_dependencyInjection).Dispose();
                _dependencyInjection = null;
            }
            if (_eventBus != null)
            {
                ((IDisposable)_eventBus).Dispose();
                _eventBus = null;
            }
            GameSubsystem.ClearSharedData();
        }



#if UNITY_EDITOR
        public virtual IInspectorInfo[] GetAllInfo()
        {
            return new IInspectorInfo[4] { GameSubsystem.SharedInfo, Services, DInjection, EventBus };
        }
#endif
    }
}