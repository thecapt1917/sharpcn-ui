using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using SharpCN.Controls;
using SharpCN.Icons;

namespace SharpCN.Tests;

public class Wave4Batch4CControlsTests
{
    private sealed class InspectableModel
    {
        [Category("Appearance")]
        [DisplayName("App Name")]
        [Description("Title text.")]
        public string Name { get; set; } = "SharpCN";

        [Category("Behavior")]
        public bool Enabled { get; set; } = true;

        [ReadOnly(true)]
        public int BuildNumber { get; set; } = 100;

        [Browsable(false)]
        public string Secret { get; set; } = "Hidden";

        public Color Accent { get; set; } = Colors.DodgerBlue;
    }

    private static void RunOnSta(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(
                    new System.Windows.Threading.DispatcherSynchronizationContext(
                        System.Windows.Threading.Dispatcher.CurrentDispatcher));
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
        {
            throw new AggregateException(captured);
        }
    }

    private static ResourceDictionary LoadGenericDictionary()
    {
        _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
        return new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/SharpCN;component/Themes/Generic.xaml", UriKind.Absolute)
        };
    }

    [Fact]
    public void Wave4Batch4C_AllControlTemplatesInstantiateWithoutError()
    {
        RunOnSta(() =>
        {
            ResourceDictionary generic = LoadGenericDictionary();

            FrameworkElement[] controls =
            [
                new PropertyGrid { SelectedObject = new InspectableModel() },
                new EmptyState { IconKind = SharpIconKind.Folder, Title = "Empty", Description = "Nothing here", Variant = EmptyStateVariant.Dashed },
                new Stepper { ActiveStepIndex = 1, Items = { new StepperItem { Title = "One" }, new StepperItem { Title = "Two" } } },
                new StepperItem { Title = "Step", Status = StepperItemStatus.Completed },
                new Alert { Variant = AlertVariant.Info, Title = "Notice", Description = "Persistent banner", IsClosable = true }
            ];

            foreach (FrameworkElement ctrl in controls)
            {
                ctrl.Resources.MergedDictionaries.Add(generic);
                if (generic[ctrl.GetType()] is Style style)
                {
                    ctrl.Style = style;
                }

                ctrl.ApplyTemplate();
                ctrl.Measure(new Size(480, 360));
                ctrl.Arrange(new Rect(0, 0, 480, 360));
            }
        });
    }

    [Fact]
    public void PropertyGrid_InspectType_CachesMetadataAndRespectsAttributes()
    {
        IReadOnlyList<PropertyDescriptorEntry> first = PropertyGrid.InspectType(typeof(InspectableModel));
        IReadOnlyList<PropertyDescriptorEntry> second = PropertyGrid.InspectType(typeof(InspectableModel));

        Assert.Same(first, second);
        Assert.DoesNotContain(first, p => p.PropertyInfo.Name == nameof(InspectableModel.Secret));

        PropertyDescriptorEntry nameEntry = Assert.Single(first, p => p.PropertyInfo.Name == nameof(InspectableModel.Name));
        Assert.Equal("App Name", nameEntry.DisplayName);
        Assert.Equal("Appearance", nameEntry.Category);
        Assert.Equal("Title text.", nameEntry.Description);
        Assert.False(nameEntry.IsReadOnly);

        PropertyDescriptorEntry buildEntry = Assert.Single(first, p => p.PropertyInfo.Name == nameof(InspectableModel.BuildNumber));
        Assert.True(buildEntry.IsReadOnly);

        IReadOnlyList<PropertyDescriptorEntry> filtered = PropertyGrid.FilterEntries(first, "appear");
        Assert.Single(filtered);
        Assert.Equal("App Name", filtered[0].DisplayName);
    }

    [Fact]
    public void Stepper_SyncsStepNumbersStatusesAndNavigation()
    {
        RunOnSta(() =>
        {
            var stepper = new Stepper();
            var s1 = new StepperItem { Title = "Step 1" };
            var s2 = new StepperItem { Title = "Step 2" };
            var s3 = new StepperItem { Title = "Step 3" };
            stepper.Items.Add(s1);
            stepper.Items.Add(s2);
            stepper.Items.Add(s3);
            stepper.SyncStepItems();

            Assert.Equal(1, s1.StepNumber);
            Assert.Equal(2, s2.StepNumber);
            Assert.Equal(3, s3.StepNumber);
            Assert.False(s1.IsLastStep);
            Assert.True(s3.IsLastStep);
            Assert.Equal(StepperItemStatus.Active, s1.Status);
            Assert.Equal(StepperItemStatus.Pending, s2.Status);

            Assert.True(stepper.NextStep());
            Assert.Equal(1, stepper.ActiveStepIndex);
            Assert.Equal(StepperItemStatus.Completed, s1.Status);
            Assert.Equal(StepperItemStatus.Active, s2.Status);

            s3.HasError = true;
            Assert.Equal(StepperItemStatus.Error, s3.Status);

            Assert.True(stepper.PreviousStep());
            Assert.Equal(0, stepper.ActiveStepIndex);
            Assert.False(stepper.PreviousStep());
        });
    }

    [Fact]
    public void Alert_Close_UpdatesIsOpenVisibilityAndRaisesClosedEvent()
    {
        RunOnSta(() =>
        {
            var alert = new Alert { Variant = AlertVariant.Info, IsClosable = true };
            bool closedRaised = false;
            alert.Closed += (_, _) => closedRaised = true;

            Assert.True(alert.IsOpen);
            Assert.Equal(Visibility.Visible, alert.Visibility);

            alert.Close();

            Assert.False(alert.IsOpen);
            Assert.Equal(Visibility.Collapsed, alert.Visibility);
            Assert.True(closedRaised);
        });
    }
}
