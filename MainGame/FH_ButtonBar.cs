using System;
using UnityEngine;

namespace FH
{
	public class FH_ButtonBar : MainButtonBar
	{
		[Header("Game Mode")]
		[SerializeField] private GenericButton collectorPlayButton;

		protected override void Awake()
		{
			base.Awake();
			buttons.Add(collectorPlayButton);
		}

		protected override void Start()
		{
			base.Start();
			collectorPlayButton?.onClick.AddListener(OnCollectorPlayAction);
		}

		protected virtual void OnCollectorPlayAction()
		{
			logger.PLAYER_DEBUG(GameLogCategory.BUTTON_BAR, "Processing OnPlayAction");
			collectorPlayButton?.GetComponent<WorldButtonBase>().PlaySfx();
		}
	}
}
