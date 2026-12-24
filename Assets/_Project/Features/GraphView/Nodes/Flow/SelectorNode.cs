
namespace Nodes
{
    [NodeCategory("Flow")]
    public class SelectorNode : CompositeNode
    {
        private int currentChild;

        public override void OnStart() => currentChild = 0;
        public override void OnStop() { }

        public override State OnUpdate()
        {
            for (; currentChild < children.Count; currentChild++)
            {
                switch (children[currentChild].Update())
                {
                    case State.Running:
                        return State.Running;
                    case State.Success:
                        return State.Success;

                }
            }
            return State.Failure;
        }
    }
}
