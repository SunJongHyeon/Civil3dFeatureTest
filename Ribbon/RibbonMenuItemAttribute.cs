using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Civil3dFeatureTest.Ribbon
{
    /// <summary>
    /// 리본 메뉴의 정렬순서를 정의하는 어트리뷰트
    /// Index 값이 작을수록 앞에 위치함
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public class RibbonMenuItemAttribute : Attribute
    {
        public int Index { get; }

        public RibbonMenuItemAttribute(int index)
        {
            Index = index;
        }
    }
}
