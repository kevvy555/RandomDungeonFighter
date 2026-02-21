using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Services
{
    /// <summary>
    /// Simple in-memory storage for item templates
    /// In a real implementation, this would persist to disk
    /// </summary>
    public sealed class TemplateStorageService
    {
        private readonly List<ItemTemplate> _templates = new();

        public IReadOnlyList<ItemTemplate> GetAllTemplates() => _templates;

        public void SaveTemplate(ItemTemplate template)
        {
            // Remove existing template with same name
            _templates.RemoveAll(t => t.Name.Equals(template.Name, StringComparison.OrdinalIgnoreCase));
            
            // Add new template
            template.CreatedDate = DateTime.Now;
            _templates.Add(template);
        }

        public void DeleteTemplate(string name)
        {
            _templates.RemoveAll(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        public ItemTemplate? GetTemplate(string name)
        {
            return _templates.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        public bool TemplateExists(string name)
        {
            return _templates.Any(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
