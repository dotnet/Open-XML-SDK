// Copyright (c) Microsoft. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using DocumentFormat.OpenXml.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace DocumentFormat.OpenXml
{
    /// <summary>
    /// Represents the base class for composite elements.
    /// </summary>
    public abstract class OpenXmlCompositeElement : OpenXmlElement
    {
        private protected const string UseGenericVersion = "Should use the generic version of this. This overload will be removed in a future version.";

        private OpenXmlElement? _lastChild;

        /// <summary>
        /// Initializes a new instance of the OpenXmlCompositeElement class.
        /// </summary>
        protected OpenXmlCompositeElement()
            : base()
        {
        }

        /// <summary>
        /// Initializes a new instance of the OpenXmlCompositeElement class using the supplied outer XML.
        /// </summary>
        /// <param name="outerXml">The outer XML of the element.</param>
        protected OpenXmlCompositeElement(string outerXml)
            : base(outerXml)
        {
        }

        /// <summary>
        /// Initializes a new instance of the OpenXmlCompositeElement class using the supplied collection of OpenXmlElement elements.
        /// </summary>
        /// <param name="childrenElements">A collection of OpenXmlElement elements.</param>
        protected OpenXmlCompositeElement(IEnumerable<OpenXmlElement> childrenElements)
            : this()
        {
            if (childrenElements is null)
            {
                throw new ArgumentNullException(nameof(childrenElements));
            }

            foreach (var child in childrenElements)
            {
                AppendChild(child);
            }
        }

        /// <summary>
        /// Initializes a new instance of the OpenXmlCompositeElement using the supplied array of OpenXmlElement elements.
        /// </summary>
        /// <param name="childrenElements">An array of OpenXmlElement elements.</param>
        protected OpenXmlCompositeElement(params OpenXmlElement[] childrenElements)
            : this()
        {
            if (childrenElements is null)
            {
                throw new ArgumentNullException(nameof(childrenElements));
            }

            foreach (var child in childrenElements)
            {
                AppendChild(child);
            }
        }

        #region public properties

        /// <summary>
        /// Gets the first child of the current OpenXmlElement element.
        /// </summary>
        /// <remarks>
        /// Returns null (Nothing in Visual Basic) if there is no such OpenXmlElement element.
        /// </remarks>
        public override OpenXmlElement? FirstChild
        {
            get
            {
                MakeSureParsed();

                var lastChild = _lastChild;

                if (lastChild is not null)
                {
                    return lastChild.Next;
                }

                return null;
            }
        }

        /// <summary>
        /// Gets the last child of the current OpenXmlElement element.
        /// Returns null (Nothing in Visual Basic) if there is no such OpenXmlElement element.
        /// </summary>
        public override OpenXmlElement? LastChild
        {
            get
            {
                MakeSureParsed();

                return _lastChild;
            }
        }

        /// <inheritdoc/>
        public override bool HasChildren => LastChild is not null;

        /// <inheritdoc/>
        public override string InnerText
        {
            get
            {
                var innerText = new StringBuilder();

                foreach (var child in ChildElements)
                {
                    innerText.Append(child.InnerText);
                }

                return innerText.ToString();
            }
        }

        /// <inheritdoc/>
        public override string InnerXml
        {
            set
            {
                // first, clear all children
                RemoveAllChildren();

                if (!string.IsNullOrEmpty(value))
                {
                    // create an outer XML by wrapping the InnerXml with this element.
                    // because XmlReader can not be created on InnerXml ( InnerXml may have several root elements ).
                    using (var w = new StringWriter(CultureInfo.InvariantCulture))
                    {
                        using (var writer2 = new XmlDOMTextWriter(w))
                        {
                            writer2.WriteStartElement(Prefix, LocalName, NamespaceUri);
                            writer2.WriteRaw(value);
                            writer2.WriteEndElement();
                        }

                        // create a temp element to parse the xml.
                        OpenXmlElement newElement = CloneNode(false);
                        newElement.OuterXml = w.ToString();

                        var child = newElement.FirstChild;
                        var next = default(OpenXmlElement);

                        // then move all children to this element.
                        while (child is not null)
                        {
                            next = child.NextSibling();

                            child = newElement.RemoveChild(child);

                            AppendChild(child);

                            child = next;
                        }
                    }
                }
            }
        }

        #endregion

        #region change children

        /// <summary>
        /// Adds the specified element to the element if it is a known child. This adds the element in the correct location according to the schema.
        /// </summary>
        /// <param name="newChild">The OpenXmlElement element to append.</param>
        /// <param name="throwOnError">A flag to indicate if the method should throw if the child could not be added.</param>
        /// <returns>Success if the element was added, otherwise <c>false</c>.</returns>
        public bool AddChild(OpenXmlElement newChild, bool throwOnError = true)
        {
            if (newChild is null)
            {
                if (throwOnError)
                {
                    throw new ArgumentNullException(nameof(newChild));
                }

                return false;
            }

            var wasAdded = Metadata.Particle.Set(this, newChild);

            if (throwOnError && !wasAdded)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsNotChild);
            }

            return wasAdded;
        }

        /// <inheritdoc/>
        [return: NotNullIfNotNull("newChild")]
        public override T? AppendChild<T>(T? newChild)
            where T : class
        {
            if (newChild is null)
            {
                return null;
            }

            if (newChild.Parent is not null)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsPartOfTree);
            }

            ElementInsertingEvent(newChild);

            var prevNode = LastChild;
            var nextNode = newChild;

            if (prevNode is null)
            {
                nextNode.Next = nextNode;
                _lastChild = nextNode;
            }
            else
            {
                nextNode.Next = prevNode.Next;
                prevNode.Next = nextNode;
                _lastChild = nextNode;
            }

            ClearChildIndex();
            newChild.Parent = this;

            ElementInsertedEvent(newChild);

            return newChild;
        }

        /// <inheritdoc/>
        [return: NotNullIfNotNull("newChild")]
        public override T? InsertAfter<T>(T? newChild, OpenXmlElement? referenceChild)
            where T : class
        {
            if (newChild is null)
            {
                return null;
            }

            if (newChild.Parent is not null)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsPartOfTree);
            }

            if (referenceChild is null)
            {
                return PrependChild(newChild);
            }

            if (referenceChild.Parent != this)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsNotChild);
            }

            ElementInsertingEvent(newChild);

            var nextNode = newChild;
            var prevNode = referenceChild;

            if (prevNode == _lastChild)
            {
                nextNode.Next = prevNode.Next;
                prevNode.Next = nextNode;
                _lastChild = nextNode;
            }
            else
            {
                var next = prevNode.Next;
                nextNode.Next = next;
                prevNode.Next = nextNode;
            }

            ClearChildIndex();
            newChild.Parent = this;

            ElementInsertedEvent(newChild);

            return newChild;
        }

        /// <inheritdoc/>
        [return: NotNullIfNotNull("newChild")]
        public override T? InsertBefore<T>(T? newChild, OpenXmlElement? referenceChild)
            where T : class
        {
            if (newChild is null)
            {
                return null;
            }

            if (newChild.Parent is not null)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsPartOfTree);
            }

            if (referenceChild is null)
            {
                return AppendChild(newChild);
            }

            if (referenceChild.Parent != this)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsNotChild);
            }

            ElementInsertingEvent(newChild);

            var prevNode = newChild;
            var nextNode = referenceChild;

            if (nextNode == FirstChild)
            {
                if (_lastChild is null)
                {
                    throw new InvalidOperationException();
                }

                prevNode.Next = nextNode;
                _lastChild.Next = prevNode;
            }
            else
            {
                var previousSibling = nextNode.PreviousSibling();

                if (previousSibling is null)
                {
                    throw new InvalidOperationException();
                }

                prevNode.Next = nextNode;
                previousSibling.Next = prevNode;
            }

            ClearChildIndex();
            newChild.Parent = this;

            ElementInsertedEvent(newChild);

            return newChild;
        }

        /// <inheritdoc/>
        [return: NotNullIfNotNull("newChild")]
        public override T? InsertAt<T>(T? newChild, int index)
            where T : class
        {
            if (newChild is null)
            {
                return null;
            }

            if (newChild.Parent is not null)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsPartOfTree);
            }

            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (index == 0)
            {
                return PrependChild(newChild);
            }

            // Inserting changes the children, so an index created here would be thrown away straight after
            OpenXmlElement? refChild;

            if (ChildIndex is { } children)
            {
                if (index > children.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                refChild = index == children.Length ? null : children[index];
            }
            else
            {
                refChild = FirstChild;

                for (var i = 0; i < index; i++)
                {
                    if (refChild is null)
                    {
                        throw new ArgumentOutOfRangeException(nameof(index));
                    }

                    refChild = refChild.NextSibling();
                }
            }

            return refChild is null ? AppendChild(newChild) : InsertBefore(newChild, refChild);
        }

        /// <inheritdoc/>
        [return: NotNullIfNotNull("newChild")]
        public override T? PrependChild<T>(T? newChild)
            where T : class
        {
            if (newChild is null)
            {
                return null;
            }

            if (newChild.Parent is not null)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsPartOfTree);
            }

            return InsertBefore(newChild, FirstChild);
        }

        /// <inheritdoc/>
        [return: NotNullIfNotNull("newChild")]
        public override T? RemoveChild<T>(T? oldChild)
            where T : class
        {
            if (oldChild is null)
            {
                return null;
            }

            if (oldChild.Parent != this)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsNotChild);
            }

            var removedElement = oldChild;
            var last = _lastChild;

            ElementRemovingEvent(removedElement);

            if (removedElement == FirstChild)
            {
                if (removedElement == _lastChild)
                {
                    _lastChild = null;
                }
                else
                {
                    if (last is null)
                    {
                        throw new InvalidOperationException();
                    }

                    var nextNode = removedElement.Next;
                    last.Next = nextNode;
                }
            }
            else if (removedElement == _lastChild)
            {
                var prevNode = removedElement.PreviousSibling();

                if (prevNode is null)
                {
                    throw new InvalidOperationException();
                }

                var next = removedElement.Next;
                prevNode.Next = next;
                _lastChild = prevNode;
            }
            else
            {
                var prevNode = removedElement.PreviousSibling();

                if (prevNode is null)
                {
                    throw new InvalidOperationException();
                }

                var next = removedElement.Next;

                prevNode.Next = next;
            }

            removedElement.Next = null;
            removedElement.Parent = null;
            ClearChildIndex();

            ElementRemovedEvent(removedElement);

            return removedElement;
        }

        /// <summary>
        /// Removes all of the current element's child elements.
        /// </summary>
        public override void RemoveAllChildren()
        {
            var element = FirstChild;
            while (element is not null)
            {
                var next = element.NextSibling();

                RemoveChild(element);

                element = next;
            }

            Debug.Assert(_lastChild is null);
        }

        /// <inheritdoc/>
        [return: NotNullIfNotNull("oldChild")]
        public override T? ReplaceChild<T>(OpenXmlElement newChild, T? oldChild)
            where T : class
        {
            if (oldChild is null)
            {
                return null;
            }

            if (newChild is null)
            {
                throw new ArgumentNullException(nameof(newChild));
            }

            if (oldChild.Parent != this)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsNotChild);
            }

            if (newChild.Parent is not null)
            {
                throw new InvalidOperationException(ExceptionMessages.ElementIsPartOfTree);
            }

            var refChild = oldChild.NextSibling();
            RemoveChild(oldChild);
            InsertBefore(newChild, refChild);
            return oldChild;
        }

        #endregion

        /// <summary>
        /// Determines whether the specified <see cref="OpenXmlElement"/> is a valid child element
        /// for this <see cref="OpenXmlCompositeElement"/> according to the schema definition.
        /// </summary>
        /// <param name="element">The <see cref="OpenXmlElement"/> to validate as a child.</param>
        /// <returns>
        /// <c>true</c> if the specified element is a valid child; otherwise, <c>false</c>.
        /// </returns>
        public virtual bool IsValidChild(OpenXmlElement element)
        {
            if (element is null)
            {
                return false;
            }

            foreach (var elem in Metadata.Children.Elements)
            {
                if (elem.Type.Name.Equals(element.Metadata.Type.Name))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Saves all of the current node's children to the specified XmlWriter.
        /// </summary>
        /// <param name="w">The XmlWriter at which to save the child nodes. </param>
        internal override void WriteContentTo(XmlWriter w)
        {
            if (HasChildren)
            {
                foreach (OpenXmlElement childElement in ChildElements)
                {
                    childElement.WriteTo(w);
                }
            }
        }

        /// <summary>
        /// Fires the ElementInserting event.
        /// </summary>
        /// <param name="element">The OpenXmlElement element to insert.</param>
        private void ElementInsertingEvent(OpenXmlElement element)
        {
            if (OpenXmlElementContext is not null)
            {
                OpenXmlElementContext.ElementInsertingEvent(element, this);
            }
        }

        /// <summary>
        /// Fires the ElementInserted event.
        /// </summary>
        /// <param name="element">The OpenXmlElement element to insert.</param>
        private void ElementInsertedEvent(OpenXmlElement element)
        {
            if (OpenXmlElementContext is not null)
            {
                OpenXmlElementContext.ElementInsertedEvent(element, this);
            }
        }

        /// <summary>
        /// Fires the ElementRemoving event.
        /// </summary>
        /// <param name="element">The OpenXmlElement element to remove.</param>
        private void ElementRemovingEvent(OpenXmlElement element)
        {
            if (OpenXmlElementContext is not null)
            {
                OpenXmlElementContext.ElementRemovingEvent(element, this);
            }
        }

        /// <summary>
        /// Fires the ElementRemoved event.
        /// </summary>
        /// <param name="element">The OpenXmlElement element to be removed.</param>
        private void ElementRemovedEvent(OpenXmlElement element)
        {
            if (OpenXmlElementContext is not null)
            {
                OpenXmlElementContext.ElementRemovedEvent(element, this);
            }
        }

        /// <summary>
        /// Populates the XML into a strong typed DOM tree.
        /// </summary>
        /// <param name="xmlReader">The XmlReader to read the XML content.</param>
        /// <param name="loadMode">Specifies a load mode that is either lazy or full.</param>
        /// <param name="context">The context of the element being loaded, which is resolved once per parse rather than per element.</param>
        private protected override void Populate(XmlReader xmlReader, OpenXmlLoadMode loadMode, OpenXmlElementContext? context)
        {
            LoadAttributes(xmlReader, context);

            if (!xmlReader.IsEmptyElement)
            {
                xmlReader.Read(); // read this element

                while (!xmlReader.EOF)
                {
                    // O15:#3024890, OpenXmlCompositeElement ignores the Whitespace NodeType.
                    if (xmlReader.NodeType == XmlNodeType.Whitespace)
                    {
                        xmlReader.Skip();
                        continue;
                    }
                    else if (xmlReader.NodeType == XmlNodeType.EndElement)
                    {
                        Debug.Assert(string.Equals(xmlReader.LocalName, LocalName, StringComparison.Ordinal));
                        xmlReader.Skip(); // move to next node
                        break;
                    }

                    OpenXmlElement element = ElementFactory(xmlReader);

                    // set parent before Load( ) call. AlternateContentChoice need parent info on loading.
                    element.Parent = this;

                    // Seed after attaching, as resolving metadata looks up the namespace resolver through the part
                    if (context is not null)
                    {
                        element.SeedMetadata(context.MetadataFactory);
                    }

                    bool isACB = element is AlternateContent;
                    if (isACB && context is not null)
                    {
                        context.ACBlockLevel++;
                    }

                    bool mcContextPushed = false;
                    if (!(element is OpenXmlMiscNode))
                    {
                        // push MC context based on the context of the child element to be loaded
                        mcContextPushed = PushMcContext(xmlReader, context);
                    }

                    // Process the element according to the MC behavior
                    var action = ElementAction.Normal;
                    if (context is not null && context.MCSettings.ProcessMode != DocumentFormat.OpenXml.Packaging.MarkupCompatibilityProcessMode.NoProcess)
                    {
                        action = context.MCContext.GetElementAction(element, context.MCSettings.TargetFileFormatVersions);
                    }

                    element.Load(xmlReader, loadMode, context);

                    if (mcContextPushed)
                    {
                        PopMcContext(context);
                    }

                    if (isACB && context is not null)
                    {
                        context.ACBlockLevel--;
                    }

                    switch (action)
                    {
                        case ElementAction.Normal:
                            {
                                AddANode(element);
                                break;
                            }

                        case ElementAction.Ignore:
                            {
                                element.Parent = null;
                                continue;
                            }

                        case ElementAction.ProcessContent:
                            {
                                element.Parent = null;
                                while (element.ChildElements.Count > 0)
                                {
                                    if (element.FirstChild is not OpenXmlElement node)
                                    {
                                        break;
                                    }

                                    node.Remove();
                                    var newnode = default(OpenXmlElement);

                                    // If node is an UnknowElement, we should try to see whether the parent element can load the node as strong typed element
                                    if (node is OpenXmlUnknownElement)
                                    {
                                        newnode = CreateElement(new(node.NamespaceUri, node.LocalName), node.Prefix);

                                        if (newnode is not OpenXmlUnknownElement)
                                        {
                                            // The following method will load the element in MCMode.Full
                                            // since the node is already MC-processed when loading as unknown type, full loading the outerXml is fine
                                            newnode.OuterXml = node.OuterXml;

                                            // unnecessary xmlns attribute will be added, remove it.
                                            RemoveUnnecessaryExtAttr(node, newnode);
                                        }
                                        else
                                        {
                                            newnode = null;
                                        }
                                    }

                                    if (newnode is not null)
                                    {
                                        AddANode(newnode);
                                    }
                                    else
                                    {
                                        // append the original node
                                        AddANode(node);
                                    }
                                }

                                break;
                            }

                        case ElementAction.ACBlock:
                            {
                                if (element is not AlternateContent acb)
                                {
                                    break;
                                }

                                // The action is only ACBlock when there is a context, which is the one it was computed from
                                var effectiveNode = context!.MCContext.GetContentFromACBlock(acb, context.MCSettings.TargetFileFormatVersions);
                                if (effectiveNode is null)
                                {
                                    break;
                                }

                                element.Parent = null;
                                effectiveNode.Parent = null;
                                while (effectiveNode.FirstChild is not null)
                                {
                                    var node = effectiveNode.FirstChild;
                                    node.Remove();
                                    AddANode(node);
                                    node.CheckMustUnderstandAttr(context);
                                }

                                break;
                            }
                    }
                }
            }
            else
            {
                xmlReader.Skip();
            }

            // Set raw outer xml to empty to indicate that it passed
            RawOuterXml = string.Empty;
        }

        private static void RemoveUnnecessaryExtAttr(OpenXmlElement node, OpenXmlElement newnode)
        {
            // Reconstruct the _nsMappings for the new node based on the original node
            node.MakeSureParsed();
            if (newnode.NamespaceDeclField is not null && node.NamespaceDeclField is not null)
            {
                newnode.NamespaceDeclField = new List<KeyValuePair<string, string>>(node.NamespaceDeclField);
            }
        }

        private protected OpenXmlElement? GetElement(in OpenXmlSchemaType type)
            => Metadata.Particle.Get(this, type);

        private protected bool SetElement(OpenXmlElement? value, OpenXmlSchemaType type)
            => Metadata.Particle.Set(this, value, type);

        /// <summary>
        /// Gets the child at an index from an array of the children, which is kept until the children change, so that
        /// reading many children by index does not walk the list for each one.
        /// </summary>
        internal OpenXmlElement GetChildAt(int index)
        {
            var children = ChildIndex ??= CreateChildIndex();

            if ((uint)index >= (uint)children.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return children[index];
        }

        internal int CountChildren()
        {
            if (ChildIndex is { } children)
            {
                return children.Length;
            }

            var count = 0;

            for (var element = FirstChild; element is not null; element = element.NextSibling())
            {
                count++;
            }

            return count;
        }

        private OpenXmlElement[] CreateChildIndex()
        {
            var last = LastChild;

            if (last is null)
            {
                return Cached.Array<OpenXmlElement>();
            }

            var count = 1;

            for (var element = last.Next!; element != last; element = element.Next!)
            {
                count++;
            }

            var children = new OpenXmlElement[count];
            var current = last;

            for (var i = 0; i < children.Length; i++)
            {
                current = current.Next!;
                children[i] = current;
            }

            return children;
        }

        private void AddANode(OpenXmlElement node)
        {
            ClearChildIndex();
            node.Parent = this;
            if (_lastChild is null)
            {
                node.Next = node;
                _lastChild = node;
            }
            else
            {
                node.Next = _lastChild.Next;
                _lastChild.Next = node;
                _lastChild = node;
            }
        }
    }
}
