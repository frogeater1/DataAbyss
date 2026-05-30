using System;
using System.Collections.Generic;
using UnityEngine;
namespace DataAbyss.Data
{
    [Serializable]
    public partial class Config
    {
        
        public string id;
        
        public string name;

        public Config CopyTo(Config _target)
        {
            _target.id = id;
            _target.name = name;
            return _target;
        }
    }
}
