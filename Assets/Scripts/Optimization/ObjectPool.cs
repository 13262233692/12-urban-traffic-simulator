using System.Collections.Generic;
using UnityEngine;
using TrafficSimulator.Core;

namespace TrafficSimulator.Optimization
{
    public class ObjectPool<T> where T : new()
    {
        private Queue<T> _pool = new Queue<T>();
        private int _maxSize = 1000;

        public int Count { get { return _pool.Count; } }
        public int MaxSize { get { return _maxSize; } set { _maxSize = value; } }

        public T Get()
        {
            if (_pool.Count > 0)
            {
                return _pool.Dequeue();
            }
            return new T();
        }

        public void Return(T obj)
        {
            if (_pool.Count < _maxSize)
            {
                _pool.Enqueue(obj);
            }
        }

        public void Clear()
        {
            _pool.Clear();
        }

        public void PreWarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _pool.Enqueue(new T());
            }
        }
    }

    public class Vector3ListPool
    {
        private static Queue<List<Vector3>> _pool = new Queue<List<Vector3>>();

        public static List<Vector3> Get()
        {
            if (_pool.Count > 0)
            {
                var list = _pool.Dequeue();
                list.Clear();
                return list;
            }
            return new List<Vector3>();
        }

        public static void Return(List<Vector3> list)
        {
            list.Clear();
            if (_pool.Count < 100)
            {
                _pool.Enqueue(list);
            }
        }
    }

    public class VehicleListPool
    {
        private static Queue<List<Vehicle>> _pool = new Queue<List<Vehicle>>();

        public static List<Vehicle> Get()
        {
            if (_pool.Count > 0)
            {
                var list = _pool.Dequeue();
                list.Clear();
                return list;
            }
            return new List<Vehicle>();
        }

        public static void Return(List<Vehicle> list)
        {
            list.Clear();
            if (_pool.Count < 100)
            {
                _pool.Enqueue(list);
            }
        }
    }
}
