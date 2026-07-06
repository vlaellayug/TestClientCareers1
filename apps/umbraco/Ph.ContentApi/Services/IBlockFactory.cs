using Ph.ContentBlocks;
using Ph.Modules.Blocks;

namespace Ph.ContentApi.Services
{
    public interface IBlockFactory
    {
        object? CreateTypedBlock(BlockListItemExtended block);
    }
}